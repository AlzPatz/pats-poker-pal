using System.Diagnostics;

namespace PatsPokerPal.Engine;

/// <summary>
/// One simulation of a <see cref="SimulationSetup"/>: exact enumeration or multi-threaded Monte Carlo.
/// Without a range it deals random opponents any two cards (the original engine, unchanged). With a range every
/// random opponent follows the per-opponent law of <see cref="RangeDealer"/>, and exact runs weight each deal by
/// its probability.
/// </summary>
internal sealed class Simulation
{
    /// <summary>Deals a worker scores between merges into the shared totals.</summary>
    private const int MergeInterval = 4096;

    private readonly SimulationSetup _setup;
    private readonly HandRanker _ranker = HandRanker.Shared;
    private readonly int? _seed;
    private readonly int _seedOffset;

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

    // Range simulations only.
    private readonly Range? _range;
    private readonly double _bluff;
    private readonly int _leadGroups;
    private readonly int _leadCards;
    private readonly long _leadDeals;
    private readonly int[] _rangeA = [];
    private readonly int[] _rangeB = [];
    private readonly bool[] _inRange = [];

    private readonly object _lock = new();
    private readonly Tally _shared = new();
    private readonly WeightedTally _weightedShared = new();
    private readonly Stopwatch _stopwatch = new();
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private bool _exact;
    private int _workerCount = 1;
    private Thread[] _threads = [];
    private volatile bool _stop;
    private bool _started;
    private bool _reachedEnd;
    private bool _isComplete;
    private int _running;
    private long? _maxHands;

    /// <param name="range">Null for any two; otherwise the opponents' range.</param>
    /// <param name="bluff">Probability 0..1 that an opponent holds any two instead of a range combo.</param>
    /// <param name="seedOffset">Added to the seed of every Monte Carlo worker.</param>
    public Simulation(SimulationSetup setup, Range? range, double bluff, int? seed, int seedOffset)
    {
        _setup = setup;
        _range = range;
        _bluff = bluff;
        _seed = seed;
        _seedOffset = seedOffset;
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

        _leadGroups = groups.Count;
        _leadCards = groups.Sum();

        for (int i = 0; i < _opponents; i++)
        {
            groups.Add(2);
        }

        _groupSizes = groups.ToArray();
        _need = groups.Sum();

        // Opponents count as ordered groups: an N! symmetric overcount that changes no percentage.
        long deals = 1;
        int poolLeft = _pool.Length;
        long leadDeals = 1;
        for (int g = 0; g < _groupSizes.Length; g++)
        {
            long choices = Choose(poolLeft, _groupSizes[g]);
            deals = checked(deals * choices);
            if (g < _leadGroups)
            {
                leadDeals = deals;
            }

            poolLeft -= _groupSizes[g];
            if (deals > OddsEngine.ExactDealLimit)
            {
                break;
            }
        }

        _leadDeals = leadDeals;

        if (_range is not null)
        {
            BuildRangeTables(_range, out _rangeA, out _rangeB, out _inRange);

            // With bluffing every free pair has positive probability, so the deal count is the closed form above.
            // Without it each opponent has r range combos (or C(n,2) pairs on a fallback): count them.
            if (_bluff <= 0)
            {
                deals = CountRangeDeals();
            }
        }

        DealCount = deals;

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

    /// <summary>Number of distinct deals (with nonzero probability), or a value above
    /// <see cref="OddsEngine.ExactDealLimit"/> once it is known to exceed it.</summary>
    public long DealCount { get; }

    public bool IsRange => _range is not null;

    public bool IsExact => _exact;

    public Task Completion => _completion.Task;

    /// <summary>Chooses exact or Monte Carlo and the worker count; call once before <see cref="Start"/>.</summary>
    public void Configure(bool exact, int workers)
    {
        _exact = exact;
        _workerCount = exact ? 1 : Math.Max(1, workers);
    }

    public void Start(long? maxHands)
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
                ThreadStart body;
                if (_exact)
                {
                    body = IsRange ? new ThreadStart(RunExactRange) : new ThreadStart(RunExact);
                }
                else if (IsRange)
                {
                    body = () => RunMonteCarloRange(index);
                }
                else
                {
                    body = () => RunMonteCarlo(index);
                }

                threads[i] = new Thread(body)
                {
                    IsBackground = true,
                    Name = _exact ? "OddsEngine exact" : $"OddsEngine worker {index}",
                };
            }

            _threads = threads;
        }

        foreach (var thread in _threads)
        {
            thread.Start();
        }
    }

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

    public OddsSnapshot Snapshot() => IsRange ? RangeSnapshot() : AnyTwoSnapshot();

    private OddsSnapshot AnyTwoSnapshot()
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
        bool exact = _exact;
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

        return new OddsSnapshot(t.Hands, handsPerSecond, exact, complete, _setup.Mode, player, second, opponents, team)
        {
            DealCount = DealCount,
        };
    }

    private OddsSnapshot RangeSnapshot()
    {
        var t = new WeightedTally();
        bool complete;
        lock (_lock)
        {
            _weightedShared.MergeInto(t);
            complete = _isComplete;
        }

        double seconds = _stopwatch.Elapsed.TotalSeconds;
        double handsPerSecond = seconds > 0 ? t.Hands / seconds : 0;
        bool exact = _exact;
        bool hasOutcome = _hasSecond || _opponents > 0;

        var player = new SeatResult(
            OddsSnapshot.Distribution(t.Player.Categories, t.Weight),
            hasOutcome ? SeatOutcome(t.Player, t.Hands, t.Weight, exact) : null,
            _playerExact);

        SeatResult? second = _hasSecond
            ? new SeatResult(
                OddsSnapshot.Distribution(t.Second.Categories, t.Weight),
                SeatOutcome(t.Second, t.Hands, t.Weight, exact),
                _secondExact)
            : null;

        CategoryDistribution? opponents = _opponents > 0
            ? OddsSnapshot.Distribution(t.OpponentCategories, t.Weight * _opponents)
            : null;

        OutcomeStats? team = _isPartner
            ? OddsSnapshot.Outcome(t.Hands, t.Weight, t.TeamWin, t.TeamTie, t.TeamLose,
                t.TeamEquitySum, t.TeamEquitySumSq, exact)
            : null;

        double fallbackPercent = t.Weight > 0 && _opponents > 0
            ? t.Fallbacks / (t.Weight * _opponents) * 100
            : 0;

        return new OddsSnapshot(t.Hands, handsPerSecond, exact, complete, _setup.Mode, player, second, opponents, team)
        {
            RangeFallbackPercent = fallbackPercent,
            DealCount = DealCount,
        };
    }

    private static OutcomeStats SeatOutcome(SeatTally seat, long hands, bool exact) =>
        OddsSnapshot.Outcome(hands, seat.Win, seat.Tie, seat.Lose, seat.EquitySum, seat.EquitySumSq, exact);

    private static OutcomeStats SeatOutcome(WeightedSeatTally seat, long hands, double weight, bool exact) =>
        OddsSnapshot.Outcome(hands, weight, seat.Win, seat.Tie, seat.Lose, seat.EquitySum, seat.EquitySumSq, exact);

    private HandIdentity Identify(Card[] hole, Card[] board)
    {
        Span<Card> seven = stackalloc Card[7];
        seven[0] = hole[0];
        seven[1] = hole[1];
        board.CopyTo(seven.Slice(2));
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
        var rng = _seed is int seed ? new Random(unchecked(seed + _seedOffset + index)) : new Random();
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

    private void RunMonteCarloRange(int index)
    {
        var worker = new Worker(this);
        var rng = _seed is int seed ? new Random(unchecked(seed + _seedOffset + index)) : new Random();
        var dealer = new RangeDealer(_pool, _range!, _bluff, _leadCards, _opponents, rng);
        bool reachedLimit = false;
        try
        {
            while (!_stop)
            {
                var drawn = dealer.Deal(out int fallbacks);
                worker.WeightedLocal.Fallbacks += fallbacks;
                worker.Score(drawn, 1.0);
                if (++worker.SinceMerge == MergeInterval)
                {
                    worker.SinceMerge = 0;
                    if (Merge(worker.WeightedLocal))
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
            Merge(worker.WeightedLocal);
            Finish(reachedLimit);
        }
    }

    private void RunExactRange()
    {
        var worker = new Worker(this);
        bool finished = false;
        try
        {
            finished = EnumerateLead(worker, new bool[_pool.Length], 0, 0, 0, 0);
        }
        finally
        {
            Merge(worker.WeightedLocal);
            Finish(finished);
        }
    }

    /// <summary>Board remainder and random player hole as nested combinations, each equally likely.</summary>
    private bool EnumerateLead(Worker w, bool[] taken, int group, int inGroup, int start, int position)
    {
        if (group == _leadGroups)
        {
            return EnumerateOpponents(w, taken, 0, position, 1.0 / _leadDeals);
        }

        if (inGroup == _groupSizes[group])
        {
            return EnumerateLead(w, taken, group + 1, 0, 0, position);
        }

        for (int i = start; i < _pool.Length; i++)
        {
            if (taken[i])
            {
                continue;
            }

            taken[i] = true;
            w.Drawn[position] = _pool[i];
            bool keepGoing = EnumerateLead(w, taken, group, inGroup + 1, i + 1, position + 1);
            taken[i] = false;
            if (!keepGoing)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Each opponent in turn, with r = range combos still free and n = free cards: P(pair) =
    /// b / C(n,2) + (1 − b) · [pair in range] / r, or 1 / C(n,2) when r = 0 (a fallback).
    /// With b = 0 only the r range combos are visited.
    /// </summary>
    private bool EnumerateOpponents(Worker w, bool[] taken, int opponent, int position, double weight)
    {
        if (opponent == _opponents)
        {
            w.Score(w.Drawn, weight);
            if (++w.SinceMerge == MergeInterval)
            {
                w.SinceMerge = 0;
                Merge(w.WeightedLocal);
            }

            return !_stop;
        }

        int r = CountFreeCombos(taken);
        if (r > 0 && _bluff <= 0)
        {
            double child = weight / r;
            for (int k = 0; k < _rangeA.Length; k++)
            {
                int a = _rangeA[k];
                int b = _rangeB[k];
                if (taken[a] || taken[b])
                {
                    continue;
                }

                taken[a] = taken[b] = true;
                w.Drawn[position] = _pool[a];
                w.Drawn[position + 1] = _pool[b];
                bool keepGoing = EnumerateOpponents(w, taken, opponent + 1, position + 2, child);
                taken[a] = taken[b] = false;
                if (!keepGoing)
                {
                    return false;
                }
            }

            return true;
        }

        int free = _pool.Length - position;
        double pairs = free * (free - 1) / 2.0;
        double outside;
        double inside;
        if (r == 0)
        {
            w.WeightedLocal.Fallbacks += (1 - _bluff) * weight;
            outside = inside = weight / pairs;
        }
        else
        {
            outside = weight * (_bluff / pairs);
            inside = weight * (_bluff / pairs + (1 - _bluff) / r);
        }

        int n = _pool.Length;
        for (int i = 0; i < n; i++)
        {
            if (taken[i])
            {
                continue;
            }

            taken[i] = true;
            w.Drawn[position] = _pool[i];
            for (int j = i + 1; j < n; j++)
            {
                if (taken[j])
                {
                    continue;
                }

                taken[j] = true;
                w.Drawn[position + 1] = _pool[j];
                double child = _inRange[i * n + j] ? inside : outside;
                bool keepGoing = EnumerateOpponents(w, taken, opponent + 1, position + 2, child);
                taken[j] = false;
                if (!keepGoing)
                {
                    taken[i] = false;
                    return false;
                }
            }

            taken[i] = false;
        }

        return true;
    }

    private int CountFreeCombos(bool[] taken)
    {
        int r = 0;
        for (int k = 0; k < _rangeA.Length; k++)
        {
            if (!taken[_rangeA[k]] && !taken[_rangeB[k]])
            {
                r++;
            }
        }

        return r;
    }

    /// <summary>Range combos as pool-index pairs, plus a pool×pool membership table.</summary>
    private void BuildRangeTables(Range range, out int[] a, out int[] b, out bool[] inRange)
    {
        int n = _pool.Length;
        var poolIndex = new int[52];
        Array.Fill(poolIndex, -1);
        for (int i = 0; i < n; i++)
        {
            poolIndex[_pool[i].Index] = i;
        }

        var listA = new List<int>();
        var listB = new List<int>();
        inRange = new bool[n * n];
        foreach (var (c1, c2) in range.Combinations())
        {
            int i = poolIndex[c1.Index];
            int j = poolIndex[c2.Index];
            if (i < 0 || j < 0)
            {
                continue;
            }

            listA.Add(Math.Min(i, j));
            listB.Add(Math.Max(i, j));
            inRange[i * n + j] = true;
            inRange[j * n + i] = true;
        }

        a = listA.ToArray();
        b = listB.ToArray();
    }

    /// <summary>
    /// Leaves of the bluff-free weighted enumeration, or a value above the limit as soon as that is certain.
    /// </summary>
    private long CountRangeDeals()
    {
        long limit = OddsEngine.ExactDealLimit;
        if (_leadDeals > limit)
        {
            return _leadDeals;
        }

        if (_opponents == 0)
        {
            return _leadDeals;
        }

        long total = 0;
        CountLead(new bool[_pool.Length], 0, 0, 0, ref total);
        return total;
    }

    private bool CountLead(bool[] taken, int group, int inGroup, int start, ref long total)
    {
        if (group == _leadGroups)
        {
            return CountOpponents(taken, 0, ref total);
        }

        if (inGroup == _groupSizes[group])
        {
            return CountLead(taken, group + 1, 0, 0, ref total);
        }

        for (int i = start; i < _pool.Length; i++)
        {
            if (taken[i])
            {
                continue;
            }

            taken[i] = true;
            bool keepGoing = CountLead(taken, group, inGroup + 1, i + 1, ref total);
            taken[i] = false;
            if (!keepGoing)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Adds the leaves below an opponent node; false once the total passes the limit.</summary>
    private bool CountOpponents(bool[] taken, int opponent, ref long total)
    {
        int free = _pool.Length - _leadCards - 2 * opponent;
        int r = CountFreeCombos(taken);
        if (opponent == _opponents - 1)
        {
            total += r > 0 ? r : Choose(free, 2);
            return total <= OddsEngine.ExactDealLimit;
        }

        if (r > 0)
        {
            for (int k = 0; k < _rangeA.Length; k++)
            {
                int a = _rangeA[k];
                int b = _rangeB[k];
                if (taken[a] || taken[b])
                {
                    continue;
                }

                taken[a] = taken[b] = true;
                bool keepGoing = CountOpponents(taken, opponent + 1, ref total);
                taken[a] = taken[b] = false;
                if (!keepGoing)
                {
                    return false;
                }
            }

            return true;
        }

        int n = _pool.Length;
        for (int i = 0; i < n; i++)
        {
            if (taken[i])
            {
                continue;
            }

            for (int j = i + 1; j < n; j++)
            {
                if (taken[j])
                {
                    continue;
                }

                taken[i] = taken[j] = true;
                bool keepGoing = CountOpponents(taken, opponent + 1, ref total);
                taken[i] = taken[j] = false;
                if (!keepGoing)
                {
                    return false;
                }
            }
        }

        return true;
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

    private bool Merge(WeightedTally local)
    {
        lock (_lock)
        {
            local.MergeInto(_weightedShared);
            local.Reset();
            return _maxHands is long max && _weightedShared.Hands >= max;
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

    internal static long Choose(int n, int k)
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

    /// <summary>Per-thread scratch: the deal being scored and local tallies.</summary>
    private sealed class Worker
    {
        private readonly Simulation _sim;
        private readonly Card[] _board = new Card[5];
        private readonly Card[] _player = new Card[2];
        private readonly Card[] _second = new Card[2];
        private readonly Card[] _seven = new Card[7];
        private readonly int[] _ranks;

        public Worker(Simulation sim)
        {
            _sim = sim;
            var setup = sim._setup;
            setup.Board.CopyTo(_board, 0);
            if (!sim._playerRandom)
            {
                setup.PlayerHole.CopyTo(_player, 0);
            }

            if (sim._hasSecond)
            {
                setup.SecondHole.CopyTo(_second, 0);
            }

            _ranks = new int[1 + (sim._hasSecond ? 1 : 0) + sim._opponents];
            Drawn = new Card[sim._need];
        }

        public Tally Local { get; } = new();

        public WeightedTally WeightedLocal { get; } = new();

        public Card[] Drawn { get; }

        public int SinceMerge;

        public void Score(ReadOnlySpan<Card> drawn)
        {
            Rank(drawn);
            DealScorer.Score(_ranks, _sim._hasSecond, _sim._isPartner, Local);
        }

        public void Score(ReadOnlySpan<Card> drawn, double weight)
        {
            Rank(drawn);
            DealScorer.Score(_ranks, _sim._hasSecond, _sim._isPartner, weight, WeightedLocal);
        }

        private void Rank(ReadOnlySpan<Card> drawn)
        {
            var s = _sim;
            int p = 0;
            for (int i = s._knownBoard; i < 5; i++)
            {
                _board[i] = drawn[p++];
            }

            if (s._playerRandom)
            {
                _player[0] = drawn[p++];
                _player[1] = drawn[p++];
            }

            _board.CopyTo(_seven, 2);
            int seat = 0;
            _ranks[seat++] = Rank(_player[0], _player[1]);
            if (s._hasSecond)
            {
                _ranks[seat++] = Rank(_second[0], _second[1]);
            }

            for (int o = 0; o < s._opponents; o++)
            {
                var first = drawn[p++];
                var secondCard = drawn[p++];
                _ranks[seat++] = Rank(first, secondCard);
            }
        }

        private int Rank(Card a, Card b)
        {
            _seven[0] = a;
            _seven[1] = b;
            return _sim._ranker.Evaluate7(_seven);
        }
    }
}
