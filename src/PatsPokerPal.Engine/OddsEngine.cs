using System.Diagnostics;

namespace PatsPokerPal.Engine;

/// <summary>
/// Odds for a <see cref="SimulationSetup"/>: exact enumeration when there are at most
/// <see cref="ExactDealLimit"/> deals, otherwise multi-threaded Monte Carlo until stopped.
/// </summary>
public sealed class OddsEngine : IDisposable
{
    public const long ExactDealLimit = 2_000_000;

    /// <summary>Deals a worker scores between merges into the shared totals.</summary>
    private const int MergeInterval = 4096;

    private readonly SimulationSetup _setup;
    private readonly HandRanker _ranker = HandRanker.Shared;
    private readonly int? _seed;
    private readonly int _workerCount;

    private readonly Card[] _pool;
    private readonly int[] _groupSizes;
    private readonly int _need;
    private readonly int _knownBoard;
    private readonly bool _playerRandom;
    private readonly bool _hasSecond;
    private readonly bool _isPartner;
    private readonly int _opponents;
    private readonly HandIdentity? _playerExact;
    private readonly HandIdentity? _secondExact;

    private readonly object _lock = new();
    private readonly Tally _shared = new();
    private readonly Stopwatch _stopwatch = new();
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private Thread[] _threads = [];
    private volatile bool _stop;
    private bool _started;
    private bool _reachedEnd;
    private bool _isComplete;
    private int _running;
    private long? _maxHands;

    public OddsEngine(SimulationSetup setup, int? seed = null, int? workerCount = null)
    {
        ArgumentNullException.ThrowIfNull(setup);
        string? reason = setup.Validate();
        if (reason is not null)
        {
            throw new ArgumentException(reason, nameof(setup));
        }

        if (workerCount is < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(workerCount), workerCount, "Need at least one worker.");
        }

        _setup = setup;
        _seed = seed;
        _knownBoard = setup.Board.Length;
        _playerRandom = setup.PlayerHole.Length == 0;
        _hasSecond = setup.HasSecondHand;
        _isPartner = setup.Mode == SimulationMode.Partner;
        _opponents = setup.RandomOpponents;

        var known = setup.PlayerHole.Concat(setup.SecondHole).Concat(setup.Board).ToArray();
        _pool = Deck.Remaining(known);

        // Unknown cards are drawn in this order: board remainder, player hole, then each random opponent.
        var groups = new List<int>();
        if (_knownBoard < 5)
        {
            groups.Add(5 - _knownBoard);
        }

        if (_playerRandom)
        {
            groups.Add(2);
        }

        for (int i = 0; i < _opponents; i++)
        {
            groups.Add(2);
        }

        _groupSizes = groups.ToArray();
        _need = groups.Sum();

        // Opponents count as ordered groups: an N! symmetric overcount that changes no percentage.
        long deals = 1;
        int poolLeft = _pool.Length;
        foreach (int size in _groupSizes)
        {
            deals = checked(deals * Choose(poolLeft, size));
            poolLeft -= size;
            if (deals > ExactDealLimit)
            {
                break;
            }
        }

        DealCount = deals;
        _workerCount = IsExact ? 1 : workerCount ?? Environment.ProcessorCount;

        if (_knownBoard == 5)
        {
            if (!_playerRandom)
            {
                _playerExact = Identify(setup.PlayerHole, setup.Board);
            }

            if (_hasSecond)
            {
                _secondExact = Identify(setup.SecondHole, setup.Board);
            }
        }
    }

    public SimulationSetup Setup => _setup;

    public SimulationMode Mode => _setup.Mode;

    /// <summary>Number of distinct deals of the unknown cards, or a value above
    /// <see cref="ExactDealLimit"/> once it is known to exceed it.</summary>
    public long DealCount { get; }

    public bool IsExact => DealCount <= ExactDealLimit;

    /// <summary>Completes once every worker has stopped and merged its counts.</summary>
    public Task Completion => _completion.Task;

    /// <summary>
    /// Starts the background run. Exact runs finish on their own. Monte Carlo runs until
    /// <see cref="Stop"/>, or until at least <paramref name="maxHands"/> hands are counted.
    /// </summary>
    public void Start(long? maxHands = null)
    {
        lock (_lock)
        {
            if (_started)
            {
                throw new InvalidOperationException("The engine has already been started.");
            }

            _started = true;
            _maxHands = maxHands;
            _running = _workerCount;
            _stopwatch.Start();

            var threads = new Thread[_workerCount];
            for (int i = 0; i < threads.Length; i++)
            {
                int index = i;
                threads[i] = IsExact
                    ? new Thread(RunExact) { IsBackground = true, Name = "OddsEngine exact" }
                    : new Thread(() => RunMonteCarlo(index)) { IsBackground = true, Name = $"OddsEngine worker {index}" };
            }

            _threads = threads;
        }

        foreach (var thread in _threads)
        {
            thread.Start();
        }
    }

    /// <summary>Stops the workers and waits for them to merge their counts.</summary>
    public void Stop()
    {
        _stop = true;
        Thread[] threads;
        lock (_lock)
        {
            threads = _threads;
            if (!_started)
            {
                _started = true;
                _completion.TrySetResult();
            }
        }

        foreach (var thread in threads)
        {
            if (thread != Thread.CurrentThread)
            {
                thread.Join();
            }
        }
    }

    public void Dispose() => Stop();

    /// <summary>A consistent copy of the results so far; cheap enough to call every frame.</summary>
    public OddsSnapshot Snapshot()
    {
        var t = new Tally();
        bool complete;
        lock (_lock)
        {
            _shared.MergeInto(t);
            complete = _isComplete;
        }

        double seconds = _stopwatch.Elapsed.TotalSeconds;
        double handsPerSecond = seconds > 0 ? t.Hands / seconds : 0;
        bool exact = IsExact;
        bool hasOutcome = _hasSecond || _opponents > 0;

        var player = new SeatResult(
            OddsSnapshot.Distribution(t.Player.Categories, t.Hands),
            hasOutcome ? SeatOutcome(t.Player, t.Hands, exact) : null,
            _playerExact);

        SeatResult? second = _hasSecond
            ? new SeatResult(
                OddsSnapshot.Distribution(t.Second.Categories, t.Hands),
                SeatOutcome(t.Second, t.Hands, exact),
                _secondExact)
            : null;

        CategoryDistribution? opponents = _opponents > 0
            ? OddsSnapshot.Distribution(t.OpponentCategories, t.Hands * _opponents)
            : null;

        OutcomeStats? team = _isPartner
            ? OddsSnapshot.Outcome(t.Hands, t.TeamWin, t.TeamTie, t.TeamLose, t.TeamEquitySum, t.TeamEquitySumSq, exact)
            : null;

        return new OddsSnapshot(t.Hands, handsPerSecond, exact, complete, Mode, player, second, opponents, team);
    }

    private static OutcomeStats SeatOutcome(SeatTally seat, long hands, bool exact) =>
        OddsSnapshot.Outcome(hands, seat.Win, seat.Tie, seat.Lose, seat.EquitySum, seat.EquitySumSq, exact);

    private HandIdentity Identify(Card[] hole, Card[] board)
    {
        Span<Card> seven = stackalloc Card[7];
        seven[0] = hole[0];
        seven[1] = hole[1];
        board.CopyTo(seven[2..]);
        int rank = _ranker.Evaluate7(seven);
        return new HandIdentity(rank, HandRanker.Category(rank), HandNamer.Name(rank));
    }

    private void RunExact()
    {
        var worker = new Worker(this);
        bool finished = false;
        try
        {
            finished = Enumerate(worker, new bool[_pool.Length], 0, 0, 0, 0);
        }
        finally
        {
            Merge(worker.Local);
            Finish(finished);
        }
    }

    /// <summary>Nested combinations over the pool, group by group. Returns false when stopped.</summary>
    private bool Enumerate(Worker w, bool[] taken, int group, int inGroup, int start, int position)
    {
        if (group == _groupSizes.Length)
        {
            w.Score(w.Drawn);
            if (++w.SinceMerge == MergeInterval)
            {
                w.SinceMerge = 0;
                Merge(w.Local);
            }

            return !_stop;
        }

        if (inGroup == _groupSizes[group])
        {
            return Enumerate(w, taken, group + 1, 0, 0, position);
        }

        for (int i = start; i < _pool.Length; i++)
        {
            if (taken[i])
            {
                continue;
            }

            taken[i] = true;
            w.Drawn[position] = _pool[i];
            bool keepGoing = Enumerate(w, taken, group, inGroup + 1, i + 1, position + 1);
            taken[i] = false;
            if (!keepGoing)
            {
                return false;
            }
        }

        return true;
    }

    private void RunMonteCarlo(int index)
    {
        var worker = new Worker(this);
        var rng = _seed is int seed ? new Random(unchecked(seed + index)) : new Random();
        var pool = (Card[])_pool.Clone();
        int need = _need;
        bool reachedLimit = false;
        try
        {
            while (!_stop)
            {
                // Partial Fisher-Yates: pool[0..need) becomes a uniform random draw.
                for (int i = 0; i < need; i++)
                {
                    int j = rng.Next(i, pool.Length);
                    (pool[i], pool[j]) = (pool[j], pool[i]);
                }

                worker.Score(pool.AsSpan(0, need));
                if (++worker.SinceMerge == MergeInterval)
                {
                    worker.SinceMerge = 0;
                    if (Merge(worker.Local))
                    {
                        reachedLimit = true;
                        _stop = true;
                        break;
                    }
                }
            }
        }
        finally
        {
            Merge(worker.Local);
            Finish(reachedLimit);
        }
    }

    /// <summary>Adds local counts to the shared totals; true once <c>maxHands</c> is reached.</summary>
    private bool Merge(Tally local)
    {
        lock (_lock)
        {
            local.MergeInto(_shared);
            local.Reset();
            return _maxHands is long max && _shared.Hands >= max;
        }
    }

    private void Finish(bool reachedEnd)
    {
        bool last;
        lock (_lock)
        {
            _reachedEnd |= reachedEnd;
            last = --_running == 0;
            if (last)
            {
                _stopwatch.Stop();
                _isComplete = _reachedEnd;
            }
        }

        if (last)
        {
            _completion.TrySetResult();
        }
    }

    private static long Choose(int n, int k)
    {
        if (k < 0 || k > n)
        {
            return 0;
        }

        long result = 1;
        for (int i = 1; i <= k; i++)
        {
            result = result * (n - k + i) / i;
        }

        return result;
    }

    /// <summary>Per-thread scratch: the deal being scored and a local tally.</summary>
    private sealed class Worker
    {
        private readonly OddsEngine _engine;
        private readonly Card[] _board = new Card[5];
        private readonly Card[] _player = new Card[2];
        private readonly Card[] _second = new Card[2];
        private readonly Card[] _seven = new Card[7];
        private readonly int[] _ranks;

        public Worker(OddsEngine engine)
        {
            _engine = engine;
            var setup = engine._setup;
            setup.Board.CopyTo(_board, 0);
            if (!engine._playerRandom)
            {
                setup.PlayerHole.CopyTo(_player, 0);
            }

            if (engine._hasSecond)
            {
                setup.SecondHole.CopyTo(_second, 0);
            }

            _ranks = new int[1 + (engine._hasSecond ? 1 : 0) + engine._opponents];
            Drawn = new Card[engine._need];
        }

        public Tally Local { get; } = new();

        public Card[] Drawn { get; }

        public int SinceMerge;

        public void Score(ReadOnlySpan<Card> drawn)
        {
            var e = _engine;
            int p = 0;
            for (int i = e._knownBoard; i < 5; i++)
            {
                _board[i] = drawn[p++];
            }

            if (e._playerRandom)
            {
                _player[0] = drawn[p++];
                _player[1] = drawn[p++];
            }

            _board.CopyTo(_seven, 2);
            int seat = 0;
            _ranks[seat++] = Rank(_player[0], _player[1]);
            if (e._hasSecond)
            {
                _ranks[seat++] = Rank(_second[0], _second[1]);
            }

            for (int o = 0; o < e._opponents; o++)
            {
                var first = drawn[p++];
                var secondCard = drawn[p++];
                _ranks[seat++] = Rank(first, secondCard);
            }

            DealScorer.Score(_ranks, e._hasSecond, e._isPartner, Local);
        }

        private int Rank(Card a, Card b)
        {
            _seven[0] = a;
            _seven[1] = b;
            return _engine._ranker.Evaluate7(_seven);
        }
    }
}
