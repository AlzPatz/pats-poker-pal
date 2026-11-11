using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Ui;

/// <summary>
/// The mock's states a–f (docs/ui-mock/design-notes.md state table, index.html STATES), built with real engine
/// results: exact states run to completion; Monte Carlo states run seeded with one worker for a fixed hand count;
/// the snapshot is then frozen into the view model before the first frame.
/// </summary>
public static class MockStates
{
    public const string Letters = "abcdef";

    /// <summary>Seed and hand count for Monte Carlo states (deterministic with one worker).</summary>
    public const int MonteCarloSeed = 1;
    public const long MonteCarloHands = 200_000;

    /// <summary>The deal for a state, without engine results.</summary>
    public static ViewModel Deal(char state) => char.ToLowerInvariant(state) switch
    {
        // a: empty start, a fully random deal vs 1; You 1 selected for the first pick.
        'a' => new ViewModel { Opponents = 1, SelectedSlot = ViewModel.You1, RunState = RunState.Running },

        // b: A♠ A♥ vs 3 random, preflop, running; Flop 1 selected.
        'b' => new ViewModel
        {
            Slots = Slots(you: "As Ah"),
            Opponents = 3,
            SelectedSlot = ViewModel.Flop1,
            RunState = RunState.Running,
        },

        // c: K♥ 9♣ on K♦ A♠ 7♥ 4♣ Q♠ vs 2 random: exact, finished; nothing selected.
        'c' => new ViewModel
        {
            Slots = Slots(you: "Kh 9c", board: "Kd As 7h 4c Qs"),
            Opponents = 2,
            SelectedSlot = -1,
            RunState = RunState.ExactFinished,
        },

        // d: A♥ K♥ vs known Q♣ Q♠ (against) on J♥ 7♥ 2♣: heads-up, exact over 990 runouts; Turn selected.
        // The mock keeps opps: 3 behind the disabled stepper; heads-up plays none.
        'd' => new ViewModel
        {
            Slots = Slots(you: "Ah Kh", known: "Qc Qs", board: "Jh 7h 2c"),
            KnownOn = true,
            WithPartner = false,
            Opponents = 3,
            SelectedSlot = ViewModel.Turn,
            RunState = RunState.ExactFinished,
        },

        // e: partner mode, J♠ J♣ + partner A♦ Q♦ vs 3 random on K♦ 7♦ 3♣, running; Turn selected.
        'e' => new ViewModel
        {
            Slots = Slots(you: "Js Jc", known: "Ad Qd", board: "Kd 7d 3c"),
            KnownOn = true,
            WithPartner = true,
            Opponents = 3,
            SelectedSlot = ViewModel.Turn,
            RunState = RunState.Running,
        },

        // f: blocked, flop incomplete (T♠ T♦ on 9♥ 8♥, 2 opponents); Flop 3 selected; no engine run.
        'f' => new ViewModel
        {
            Slots = Slots(you: "Ts Td", board: "9h 8h"),
            Opponents = 2,
            SelectedSlot = ViewModel.Flop3,
            RunState = RunState.Blocked,
        },

        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Mock states are a to f."),
    };

    /// <summary>Whether a state runs the engine as Monte Carlo (a, b, e), exact (c, d) or not at all (f).</summary>
    public static bool IsMonteCarlo(char state) => char.ToLowerInvariant(state) is 'a' or 'b' or 'e';

    /// <summary>Builds a state's view model and runs the engine synchronously to a frozen snapshot.</summary>
    public static ViewModel Build(char state)
    {
        var vm = Deal(state);
        if (vm.Gate() is not null)
        {
            return vm with { RunState = RunState.Blocked, Odds = null };
        }

        return vm with { Odds = Run(vm.ToSetup(), IsMonteCarlo(state)) };
    }

    /// <summary>Runs the engine to completion: exact to the end, Monte Carlo seeded on one worker.</summary>
    public static OddsSnapshot Run(SimulationSetup setup, bool monteCarlo)
    {
        using var engine = monteCarlo
            ? new OddsEngine(setup, seed: MonteCarloSeed, workerCount: 1)
            : new OddsEngine(setup);
        engine.Start(monteCarlo ? MonteCarloHands : null);
        engine.Completion.Wait();
        return engine.Snapshot();
    }

    private static Card?[] Slots(string you = "", string known = "", string board = "")
    {
        var slots = new Card?[ViewModel.SlotCount];
        Fill(slots, ViewModel.You1, you);
        Fill(slots, ViewModel.Known1, known);
        Fill(slots, ViewModel.Flop1, board);
        return slots;
    }

    private static void Fill(Card?[] slots, int start, string cards)
    {
        var parsed = Card.ParseMany(cards);
        for (int i = 0; i < parsed.Length; i++)
        {
            slots[start + i] = parsed[i];
        }
    }
}
