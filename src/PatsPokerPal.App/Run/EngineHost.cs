using PatsPokerPal.App.Ui;
using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Run;

/// <summary>
/// Keeps the engine run in step with the deal, once per fixed update: no run while the deal is blocked; a fresh run
/// whenever the deal changes (even when paused or finished); no run while paused; otherwise one
/// <see cref="IOddsRun.Snapshot"/> per tick, with an exact run that has completed marked
/// <see cref="RunState.ExactFinished"/>. Old runs are handed to the retire action, which by default disposes them
/// on the thread pool, because <see cref="OddsEngine.Stop"/> joins the worker threads and the frame loop must
/// never block.
/// </summary>
public sealed class EngineHost : IDisposable
{
    private readonly Func<SimulationSetup, IOddsRun> _factory;
    private readonly Action<IOddsRun> _retire;
    private IOddsRun? _run;
    private string? _key;

    public EngineHost(Func<SimulationSetup, IOddsRun> factory, Action<IOddsRun>? retire = null)
    {
        _factory = factory;
        _retire = retire ?? RetireInBackground;
    }

    /// <summary>The default retire action: dispose the old run off the frame loop.</summary>
    public static void RetireInBackground(IOddsRun run) => Task.Run(run.Dispose);

    /// <summary>The current run, or null (for tests).</summary>
    public IOddsRun? Current => _run;

    /// <summary>Advances the run for this tick and returns the view model with its run state and odds.</summary>
    public ViewModel Tick(ViewModel vm)
    {
        string key = vm.DealKey;

        // (a) Blocked: no run, no odds.
        if (vm.Gate() is not null)
        {
            Retire();
            _key = key;
            return vm.RunState == RunState.Blocked && vm.Odds is null ? vm : vm with { RunState = RunState.Blocked, Odds = null };
        }

        // (b) Any change to the deal restarts the run.
        if (key != _key)
        {
            Retire();
            _key = key;
            return StartRun(vm);
        }

        // (c) Paused: stop the run, keep the last numbers.
        if (vm.RunState == RunState.Paused)
        {
            Retire();
            return vm;
        }

        // (d) Run after Stop starts a new run; a finished exact run stays finished until the deal changes.
        if (_run is null)
        {
            return StartRun(vm);
        }

        if (vm.RunState == RunState.ExactFinished)
        {
            return vm;
        }

        return Read(vm, _run);
    }

    /// <summary>Stops the current run synchronously (shutdown only).</summary>
    public void Dispose()
    {
        var run = _run;
        _run = null;
        run?.Dispose();
    }

    private ViewModel StartRun(ViewModel vm)
    {
        var run = _factory(vm.ToSetup());
        _run = run;
        run.Start();
        return Read(vm, run);
    }

    private static ViewModel Read(ViewModel vm, IOddsRun run)
    {
        var odds = run.Snapshot();
        var state = odds.IsComplete && run.IsExact ? RunState.ExactFinished : RunState.Running;
        return vm with { Odds = odds, RunState = state };
    }

    private void Retire()
    {
        var run = _run;
        _run = null;
        if (run is not null)
        {
            _retire(run);
        }
    }
}
