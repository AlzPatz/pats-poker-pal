using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Run;

/// <summary>One background odds run for one deal: the slice of <see cref="OddsEngine"/> the engine host uses.</summary>
public interface IOddsRun : IDisposable
{
    /// <summary>True when the run enumerates every deal and finishes on its own.</summary>
    bool IsExact { get; }

    /// <summary>Starts the background workers (Monte Carlo runs until stopped).</summary>
    void Start();

    /// <summary>Stops the workers and waits for them (may block: never call it from the frame loop).</summary>
    void Stop();

    /// <summary>A consistent copy of the results so far; cheap enough for every frame.</summary>
    OddsSnapshot Snapshot();
}

/// <summary>The real run: an <see cref="OddsEngine"/> started with no hand limit.</summary>
public sealed class OddsEngineRun : IOddsRun
{
    private readonly OddsEngine _engine;

    public OddsEngineRun(OddsEngine engine)
    {
        _engine = engine;
    }

    public bool IsExact => _engine.IsExact;

    public void Start() => _engine.Start();

    public void Stop() => _engine.Stop();

    public OddsSnapshot Snapshot() => _engine.Snapshot();

    public void Dispose() => _engine.Dispose();
}
