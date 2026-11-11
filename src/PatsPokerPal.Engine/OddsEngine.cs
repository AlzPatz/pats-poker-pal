namespace PatsPokerPal.Engine;

/// <summary>
/// Odds for a <see cref="SimulationSetup"/>: exact enumeration when there are at most
/// <see cref="ExactDealLimit"/> deals, otherwise multi-threaded Monte Carlo until stopped.
/// When the setup has an opponent range (<see cref="SimulationSetup.HasOpponentRange"/>) the engine is dual: it runs
/// "vs any two" and "vs range + bluffs" side by side, and <see cref="Snapshot"/> carries both.
/// </summary>
public sealed class OddsEngine : IDisposable
{
    public const long ExactDealLimit = 2_000_000;

    /// <summary>Added to the seed of the vs-range workers so they don't replay the any-two draws.</summary>
    internal const int RangeSeedOffset = 1000;

    private readonly SimulationSetup _setup;
    private readonly Simulation _anyTwo;
    private readonly Simulation? _vsRange;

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
        IsDual = setup.HasOpponentRange;
        _anyTwo = new Simulation(setup, range: null, bluff: 0, seed, seedOffset: 0);
        int workers = workerCount ?? Environment.ProcessorCount;

        if (!IsDual)
        {
            DealCount = _anyTwo.DealCount;
            _anyTwo.Configure(IsExact, workers);
            return;
        }

        _vsRange = new Simulation(setup, setup.OpponentRange, setup.BluffPercent / 100.0, seed, RangeSeedOffset);
        DealCount = Math.Max(_anyTwo.DealCount, _vsRange.DealCount);

        // Each simulation is exact when its own count fits. The vs-range count never exceeds the any-two count,
        // so either both are exact, both Monte Carlo (half the workers each), or only vs-range is exact (one
        // thread) and any two takes the remaining workers.
        bool anyTwoExact = _anyTwo.DealCount <= ExactDealLimit;
        bool vsRangeExact = _vsRange.DealCount <= ExactDealLimit;
        if (!anyTwoExact && !vsRangeExact)
        {
            _anyTwo.Configure(false, Math.Max(1, workers / 2));
            _vsRange.Configure(false, Math.Max(1, workers - workers / 2));
        }
        else
        {
            _anyTwo.Configure(anyTwoExact, anyTwoExact ? 1 : Math.Max(1, vsRangeExact ? workers - 1 : workers / 2));
            _vsRange.Configure(vsRangeExact, vsRangeExact ? 1 : Math.Max(1, workers - workers / 2));
        }
    }

    public SimulationSetup Setup => _setup;

    public SimulationMode Mode => _setup.Mode;

    /// <summary>True when two simulations run: "vs any two" and "vs range + bluffs".</summary>
    public bool IsDual { get; }

    /// <summary>Number of distinct deals of the unknown cards, or a value above
    /// <see cref="ExactDealLimit"/> once it is known to exceed it. In a dual run, the larger of the two
    /// simulations' counts.</summary>
    public long DealCount { get; }

    /// <summary>True when every simulation is exact.</summary>
    public bool IsExact => DealCount <= ExactDealLimit;

    /// <summary>Completes once every worker of every simulation has stopped and merged its counts.</summary>
    public Task Completion => _vsRange is null
        ? _anyTwo.Completion
        : Task.WhenAll(_anyTwo.Completion, _vsRange.Completion);

    /// <summary>
    /// Starts the background run. Exact runs finish on their own. Monte Carlo runs until
    /// <see cref="Stop"/>, or until at least <paramref name="maxHands"/> hands are counted (per simulation).
    /// </summary>
    public void Start(long? maxHands = null)
    {
        _anyTwo.Start(maxHands);
        _vsRange?.Start(maxHands);
    }

    /// <summary>Stops the workers and waits for them to merge their counts.</summary>
    public void Stop()
    {
        _anyTwo.Stop();
        _vsRange?.Stop();
    }

    public void Dispose() => Stop();

    /// <summary>
    /// A consistent copy of the results so far; cheap enough to call every frame. In a dual run the top-level
    /// fields are the vs-range result (the headline), with <see cref="OddsSnapshot.AnyTwo"/> and
    /// <see cref="OddsSnapshot.VsRange"/> set; <see cref="OddsSnapshot.IsComplete"/> then needs both done.
    /// </summary>
    public OddsSnapshot Snapshot()
    {
        if (_vsRange is null)
        {
            return _anyTwo.Snapshot();
        }

        var anyTwo = _anyTwo.Snapshot();
        var vsRange = _vsRange.Snapshot();
        return vsRange with
        {
            IsComplete = anyTwo.IsComplete && vsRange.IsComplete,
            AnyTwo = anyTwo,
            VsRange = vsRange,
            DealCount = DealCount,
        };
    }
}
