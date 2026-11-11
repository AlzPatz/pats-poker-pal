using PatsPokerPal.App.Run;
using PatsPokerPal.App.Ui;
using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Tests;

/// <summary>
/// The engine lifecycle with a fake run (no threads): one run per deal, restarted on any change, stopped while paused
/// or blocked, exact runs finishing themselves, and nothing but <see cref="IOddsRun.Snapshot"/> per steady tick.
/// </summary>
public class EngineHostTests
{
    private sealed class FakeRun : IOddsRun
    {
        private int _stops;
        private int _disposes;

        public FakeRun(SimulationSetup setup)
        {
            Setup = setup;
        }

        public SimulationSetup Setup { get; }

        public bool IsExact { get; set; }

        public OddsSnapshot Next { get; set; } = Snap(complete: false, exact: false);

        public int Starts { get; private set; }

        public int Snapshots { get; private set; }

        public int Stops => Volatile.Read(ref _stops);

        public int Disposes => Volatile.Read(ref _disposes);

        /// <summary>Every call in order, to show what a tick did.</summary>
        public List<string> Calls { get; } = [];

        public void Start()
        {
            Starts++;
            lock (Calls)
            {
                Calls.Add("Start");
            }
        }

        public void Stop()
        {
            Interlocked.Increment(ref _stops);
            lock (Calls)
            {
                Calls.Add("Stop");
            }
        }

        public OddsSnapshot Snapshot()
        {
            Snapshots++;
            lock (Calls)
            {
                Calls.Add("Snapshot");
            }

            return Next;
        }

        public void Dispose()
        {
            Interlocked.Increment(ref _disposes);
            Stop();
        }
    }

    private static OddsSnapshot Snap(bool complete, bool exact, long hands = 1000) => new(
        hands,
        1e6,
        exact,
        complete,
        SimulationMode.Single,
        new SeatResult(new CategoryDistribution(new double[9], Array.Empty<HandCategory>(), 0),
            new OutcomeStats(50, 1, 49, 50.5, exact ? 0 : 0.3), null),
        null,
        null,
        null);

    private readonly List<FakeRun> _runs = [];

    private EngineHost Host(bool exact = false, Action<IOddsRun>? retire = null, bool synchronousRetire = true) =>
        new(setup =>
        {
            var run = new FakeRun(setup) { IsExact = exact };
            _runs.Add(run);
            return run;
        }, synchronousRetire ? retire ?? (r => r.Dispose()) : null);

    private static ViewModel AcesVsThree => MockStates.Deal('b'); // A♠ A♥ vs 3, valid, Running

    private static ViewModel WithFlop(ViewModel vm) => InputController.Type(vm with { SelectedSlot = ViewModel.Flop1 }, "2c 3c 4c", 0);

    [Fact]
    public void The_first_valid_tick_creates_and_starts_one_run_and_reads_it()
    {
        var host = Host();
        var vm = host.Tick(AcesVsThree);
        var run = Assert.Single(_runs);
        Assert.Equal(1, run.Starts);
        Assert.Equal("Start,Snapshot", string.Join(",", run.Calls));
        Assert.Equal(RunState.Running, vm.RunState);
        Assert.Same(run.Next, vm.Odds);
        Assert.Equal(2, run.Setup.PlayerHole.Length);
        Assert.Equal(3, run.Setup.RandomOpponents);
        Assert.Same(run, host.Current);
    }

    [Fact]
    public void Identical_ticks_only_call_Snapshot()
    {
        var host = Host();
        var vm = host.Tick(AcesVsThree);
        var run = Assert.Single(_runs);
        run.Calls.Clear();
        for (int i = 0; i < 20; i++)
        {
            var fresh = Snap(complete: false, exact: false, hands: 1000 + i);
            run.Next = fresh;
            vm = host.Tick(vm);
            Assert.Same(fresh, vm.Odds); // hands update live
            Assert.Equal(RunState.Running, vm.RunState);
        }

        Assert.Single(_runs);
        Assert.Equal(1, run.Starts);
        Assert.Equal(0, run.Stops);
        Assert.Equal(20, run.Calls.Count);
        Assert.All(run.Calls, c => Assert.Equal("Snapshot", c));
    }

    [Fact]
    public void A_deal_change_stops_the_old_run_and_starts_a_new_one()
    {
        var host = Host();
        var vm = host.Tick(AcesVsThree);
        vm = host.Tick(WithFlop(vm));
        Assert.Equal(2, _runs.Count);
        Assert.Equal(1, _runs[0].Stops);
        Assert.Equal(1, _runs[1].Starts);
        Assert.Equal(3, _runs[1].Setup.Board.Length);
        Assert.Same(_runs[1], host.Current);

        // Any change counts: opponents, the known hand switch, partner mode.
        vm = host.Tick(InputController.Key(vm, InputKey.Plus, 0));
        Assert.Equal(3, _runs.Count);
        Assert.Equal(4, _runs[2].Setup.RandomOpponents);
        Assert.Equal(1, _runs[1].Stops);
        Assert.Equal(RunState.Running, vm.RunState);
    }

    [Fact]
    public void An_exact_run_that_completes_marks_itself_finished_and_is_not_restarted()
    {
        var host = Host(exact: true);
        var vm = host.Tick(AcesVsThree);
        Assert.Equal(RunState.Running, vm.RunState);
        var run = Assert.Single(_runs);

        var done = Snap(complete: true, exact: true);
        run.Next = done;
        vm = host.Tick(vm);
        Assert.Equal(RunState.ExactFinished, vm.RunState);
        Assert.Same(done, vm.Odds);

        int snapshots = run.Snapshots;
        for (int i = 0; i < 5; i++)
        {
            vm = host.Tick(vm);
            Assert.Equal(RunState.ExactFinished, vm.RunState);
        }

        Assert.Single(_runs);
        Assert.Equal(1, run.Starts);
        Assert.Equal(0, run.Stops);
        Assert.True(run.Snapshots >= snapshots);
        Assert.Same(done, vm.Odds);

        // Space does nothing once finished; a deal change starts a new run.
        Assert.Equal(RunState.ExactFinished, InputController.Key(vm, InputKey.Space, 0).RunState);
        vm = host.Tick(WithFlop(vm));
        Assert.Equal(2, _runs.Count);
        Assert.Equal(RunState.Running, vm.RunState);
    }

    [Fact]
    public void A_complete_monte_carlo_snapshot_is_not_exact_finished()
    {
        var host = Host(exact: false);
        var vm = host.Tick(AcesVsThree);
        _runs[0].Next = Snap(complete: true, exact: false);
        Assert.Equal(RunState.Running, host.Tick(vm).RunState);
    }

    [Fact]
    public void Paused_stops_the_run_keeps_the_odds_and_starts_nothing()
    {
        var host = Host();
        var vm = host.Tick(AcesVsThree);
        var odds = vm.Odds;
        var paused = InputController.Key(vm, InputKey.Space, 0);
        Assert.Equal(RunState.Paused, paused.RunState);

        for (int i = 0; i < 3; i++)
        {
            paused = host.Tick(paused);
            Assert.Equal(RunState.Paused, paused.RunState);
            Assert.Same(odds, paused.Odds);
        }

        var run = Assert.Single(_runs);
        Assert.Equal(1, run.Stops);
        Assert.Null(host.Current);
    }

    [Fact]
    public void Running_again_after_paused_starts_a_new_run()
    {
        var host = Host();
        var vm = host.Tick(AcesVsThree);
        vm = host.Tick(InputController.Key(vm, InputKey.Space, 0)); // pause
        vm = host.Tick(InputController.Key(vm, InputKey.Space, 0)); // run
        Assert.Equal(2, _runs.Count);
        Assert.Equal(1, _runs[1].Starts);
        Assert.Equal(RunState.Running, vm.RunState);
        Assert.Same(_runs[1].Next, vm.Odds);
    }

    [Fact]
    public void A_deal_change_while_paused_restarts_the_run()
    {
        var host = Host();
        var vm = host.Tick(AcesVsThree);
        vm = host.Tick(InputController.Key(vm, InputKey.Space, 0));
        vm = host.Tick(WithFlop(vm));
        Assert.Equal(2, _runs.Count);
        Assert.Equal(RunState.Running, vm.RunState);
    }

    [Fact]
    public void A_blocked_deal_has_no_run_and_no_odds()
    {
        var host = Host();
        var blocked = host.Tick(MockStates.Deal('f')); // flop incomplete
        Assert.Empty(_runs);
        Assert.Equal(RunState.Blocked, blocked.RunState);
        Assert.Null(blocked.Odds);
        Assert.Null(host.Current);

        // A running deal that becomes blocked stops its run and drops the odds.
        var vm = host.Tick(AcesVsThree);
        Assert.NotNull(vm.Odds);
        var half = vm with { Slots = new Card?[] { Card.Parse("As"), null, null, null, null, null, null, null, null } };
        var after = host.Tick(half);
        Assert.Equal(RunState.Blocked, after.RunState);
        Assert.Null(after.Odds);
        Assert.Equal(1, _runs[0].Stops);
        Assert.Single(_runs);

        // Space is a no-op while blocked.
        Assert.Equal(RunState.Blocked, InputController.Key(after, InputKey.Space, 0).RunState);
    }

    [Fact]
    public void The_empty_deal_runs_fully_random()
    {
        var host = Host();
        var vm = host.Tick(MockStates.Deal('a'));
        var run = Assert.Single(_runs);
        Assert.Empty(run.Setup.PlayerHole);
        Assert.Equal(1, run.Setup.RandomOpponents);
        Assert.Equal(RunState.Running, vm.RunState);
    }

    [Fact]
    public void The_default_retire_disposes_the_old_run_off_the_calling_thread()
    {
        var host = Host(synchronousRetire: false);
        var vm = host.Tick(AcesVsThree);
        host.Tick(WithFlop(vm));
        Assert.Equal(2, _runs.Count);
        Assert.True(SpinWait.SpinUntil(() => _runs[0].Disposes == 1, TimeSpan.FromSeconds(10)),
            "the retired run was never disposed");
        Assert.Equal(0, _runs[1].Disposes);
    }

    [Fact]
    public void Dispose_stops_the_current_run()
    {
        var host = Host();
        host.Tick(AcesVsThree);
        host.Dispose();
        Assert.Equal(1, _runs[0].Disposes);
        Assert.Null(host.Current);
    }
}
