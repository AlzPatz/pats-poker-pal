using PatsPokerPal.App.Ui;
using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Tests;

/// <summary>
/// The mock's states built with real engine results. Exact states (c, d) must match the mock's numbers to the shown
/// 2 dp (sim/states.json in the mock asset). Monte Carlo states are checked within our own 95% margin: a against the
/// exact symmetric 50, e against a 20M-deal engine reference (+0.05 slack), and b against the mock plus the mock's
/// 95% margin, 1.96·sd/√n with sd and n from sim/states.json (no engine reference value for b is available).
/// The range states g/h: vs any two against the mock plus its margin (sim/ranges.json), vs range against a longer
/// engine run of the same setup.
/// </summary>
public class MockStateTests
{
    private static ViewModel State(char c) => BuiltStates.Get(c);

    private static void AssertRounded(double[] expected, IReadOnlyList<double> actual)
    {
        Assert.Equal(expected.Length, actual.Count);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], Math.Round(actual[i], 2));
        }
    }

    private static double MockMargin(double sd, int n) => 1.96 * sd / Math.Sqrt(n);

    private static void AssertWithin(double expected, OutcomeStats ours, double expectedMargin)
    {
        double tolerance = ours.EquityMarginPercent + expectedMargin;
        Assert.True(Math.Abs(ours.EquityPercent - expected) <= tolerance,
            $"equity {ours.EquityPercent:0.0000} vs expected {expected} (tolerance {tolerance:0.0000})");
    }

    [Fact]
    public void State_c_is_exact_and_matches_the_mock()
    {
        var vm = State('c');
        var odds = vm.Odds!;
        Assert.True(odds.IsExact);
        Assert.True(odds.IsComplete);
        Assert.Equal(RunState.ExactFinished, vm.RunState);
        Assert.Equal(893_970, odds.Hands); // C(45,2)·C(43,2), opponents as ordered groups

        var you = odds.Player.Outcome!;
        Assert.Equal(60.12, Math.Round(you.EquityPercent, 2));
        Assert.Equal(59.64, Math.Round(you.WinPercent, 2));
        Assert.Equal(0.95, Math.Round(you.TiePercent, 2));
        Assert.Equal(39.41, Math.Round(you.LosePercent, 2));
        Assert.Equal(0, you.EquityMarginPercent);
        Assert.Equal("Pair of Kings (A Q 9 kickers)", odds.Player.ExactHand!.Name);

        AssertRounded(new[] { 0, 0, 0, 0, 0, 0, 0, 100.0, 0 }, odds.Player.Categories.Percent);
        AssertRounded(new[] { 0, 0, 0, 0, 1.62, 1.31, 7.88, 48.38, 40.81 }, odds.Opponents!.Percent);

        Assert.Equal("Deals enumerated", vm.FooterHandsLabel);
        Assert.Equal("446,985", vm.FooterHandsValue);
        Assert.Equal("Finished in", vm.FooterSpeedLabel);
        Assert.Equal("Exact", vm.FooterMethodValue);
        Assert.Equal(("Final", "Pair of Kings (A Q 9 kickers)"), vm.MadeHandLine(0));
        Assert.Equal("River", vm.StageText());
        Assert.Equal(("vs 2 random", "opponents"), vm.ModeChip());
        Assert.Null(vm.Gate());
    }

    [Fact]
    public void State_d_is_exact_over_990_runouts_and_matches_the_mock()
    {
        var vm = State('d');
        var odds = vm.Odds!;
        Assert.True(odds.IsExact);
        Assert.Equal(990, odds.Hands);
        Assert.Equal(SimulationMode.HeadsUp, odds.Mode);

        var you = odds.Player.Outcome!;
        Assert.Equal(54.44, Math.Round(you.EquityPercent, 2));
        Assert.Equal(54.44, Math.Round(you.WinPercent, 2));
        Assert.Equal(0, Math.Round(you.TiePercent, 2));
        Assert.Equal(45.56, Math.Round(you.LosePercent, 2));
        Assert.Equal(45.56, Math.Round(odds.SecondHand!.Outcome!.EquityPercent, 2));

        AssertRounded(new[] { 0.10, 0, 0, 36.26, 0.30, 1.31, 7.88, 33.23, 20.91 }, odds.Player.Categories.Percent);
        AssertRounded(new[] { 0, 0.10, 2.73, 0, 0, 6.87, 38.48, 51.82, 0 }, odds.SecondHand.Categories.Percent);

        Assert.Equal("Runouts enumerated", vm.FooterHandsLabel);
        Assert.Equal("990", vm.FooterHandsValue);
        Assert.Equal(("Heads-up", "vs known hand"), vm.ModeChip());
        Assert.Equal(0, vm.ShownOpponents);
        Assert.Equal("Flop", vm.StageText());
        Assert.Equal("Now", vm.MadeHandLine(0)!.Value.Label);
        Assert.Equal("Pair of Queens (J 7 2 kickers)", vm.MadeHandLine(1)!.Value.Text);
    }

    [Fact]
    public void State_b_is_within_the_monte_carlo_margin_of_the_mock()
    {
        var vm = State('b');
        var odds = vm.Odds!;
        Assert.False(odds.IsExact);
        Assert.True(odds.Hands >= MockStates.MonteCarloHands);
        Assert.Equal(RunState.Running, vm.RunState);
        AssertWithin(63.70, odds.Player.Outcome!, MockMargin(47.958, 60000));
        Assert.Equal("Hands simulated", vm.FooterHandsLabel);
        Assert.Equal("Monte Carlo", vm.FooterMethodValue);
        Assert.EndsWith("M/s", vm.FooterSpeedValue);
        Assert.Equal(("Now", "Pair of Aces"), vm.MadeHandLine(0));
    }

    // Reference equities for state e from a 20,015,116-deal engine run (manager, ticket comment 2026-11-11):
    // team 68.039, you 22.605 (±0.018), partner 45.433. The mock's 68.37 / 23.03 / 45.34 came from a noisy browser
    // Monte Carlo that is off truth by more than its own margin, so they are display copy, not truth.
    // ReferenceSlack covers the reference run's own ±0.018 margin with room for rounding.
    private const double ReferenceSlack = 0.05;

    [Fact]
    public void State_e_partner_mode_is_within_the_monte_carlo_margin_of_the_reference()
    {
        var vm = State('e');
        var odds = vm.Odds!;
        Assert.Equal(SimulationMode.Partner, odds.Mode);
        Assert.False(odds.IsExact);
        AssertWithin(68.039, odds.Team!, ReferenceSlack);
        AssertWithin(22.605, odds.Player.Outcome!, ReferenceSlack);
        AssertWithin(45.433, odds.SecondHand!.Outcome!, ReferenceSlack);
        Assert.Equal(("Team", "you + partner vs 3 random"), vm.ModeChip());
        Assert.Equal("Pair of Jacks (K 7 3 kickers)", vm.MadeHandLine(0)!.Value.Text);
    }

    [Fact]
    public void State_a_is_a_random_deal_within_its_margin_of_an_even_split()
    {
        var vm = State('a');
        var odds = vm.Odds!;
        Assert.False(vm.AnyCard);
        Assert.Equal(ViewModel.You1, vm.SelectedSlot);
        AssertWithin(50.0, odds.Player.Outcome!, 0);
        Assert.Equal("Preflop · random deal", vm.StageText());
        Assert.Equal(("vs 1 random", "opponent"), vm.ModeChip());
        Assert.Equal("Random deal", vm.MadeHandLine(0)!.Value.Label);
    }

    // State g's vs-range equity is checked against a longer engine run of the same setup, not the mock's 47.51: the
    // mock's Tight is the explicit 128-combo list (design notes), the app's preset is 134 combos from the preflop
    // equity order (that 128-combo figure is guarded in the engine's RangeEngineTests). The reference is computed
    // here, seeded, 1,000,000 hands per half on all workers; its own margin goes into the tolerance, and
    // ReferenceSlack adds room for rounding as for state e.
    private static readonly Lazy<OddsSnapshot> RangeReference = new(() =>
    {
        using var engine = new OddsEngine(MockStates.Deal('g').ToSetup(), seed: 2, workerCount: null);
        engine.Start(1_000_000);
        engine.Completion.Wait();
        return engine.Snapshot();
    });

    [Theory]
    [InlineData('g')]
    [InlineData('h')]
    public void States_g_and_h_show_both_equities_from_seeded_runs(char state)
    {
        var vm = State(state);
        var odds = vm.Odds!;
        Assert.Equal(1, vm.Opponents);
        Assert.Equal(RunState.Running, vm.RunState);
        Assert.Equal("Tight", vm.RangeLabel);
        Assert.Equal(25, vm.BluffPercent);
        Assert.Equal(state == 'h', vm.RangeTabOpen);
        Assert.Equal(new[] { Card.Parse("Ah"), Card.Parse("Jd") }, vm.YouCards);
        Assert.Equal(ViewModel.Flop1, vm.SelectedSlot);

        Assert.NotNull(odds.AnyTwo);
        Assert.NotNull(odds.VsRange);
        Assert.False(odds.IsExact);
        Assert.True(odds.AnyTwo!.Hands >= MockStates.MonteCarloHands);
        Assert.True(odds.VsRange!.Hands >= MockStates.MonteCarloHands);
        Assert.True(vm.IsDual);
        Assert.Same(odds.AnyTwo, vm.AnyTwoOdds);
        Assert.Equal("Monte Carlo ×2", vm.FooterMethodValue);
        Assert.StartsWith("2 × ", vm.FooterHandsValue, StringComparison.Ordinal);

        // vs any two cards: the range plays no part in this half, so it is checked against the mock like state b,
        // with the mock's 95% margin from sim/ranges.json (any: sd 47.52 at 60,000 deals).
        AssertWithin(63.82, odds.AnyTwo.Player.Outcome!, MockMargin(47.520, 60000));

        // vs their range + 25% bluffs: within our margin plus the reference's of a longer run of the same setup.
        var reference = RangeReference.Value.VsRange!.Player.Outcome!;
        AssertWithin(reference.EquityPercent, odds.VsRange.Player.Outcome!, reference.EquityMarginPercent + ReferenceSlack);
        Assert.Same(odds.VsRange.Player.Outcome, odds.Player.Outcome); // the headline mirrors the range half
    }

    [Fact]
    public void State_h_is_state_g_with_the_range_tab_open()
    {
        var g = MockStates.Deal('g');
        var h = MockStates.Deal('h');
        Assert.False(g.RangeTabOpen);
        Assert.True(h.RangeTabOpen);
        Assert.Equal(g.DealKey, h.DealKey);
        Assert.Equal(g.OpponentRange, h.OpponentRange);
        Assert.Equal(g.BluffPercent, h.BluffPercent);
        Assert.True(MockStates.IsMonteCarlo('g'));
        Assert.True(MockStates.IsMonteCarlo('h'));
        Assert.Equal("abcdefgh", MockStates.Letters);
        Assert.Throws<ArgumentOutOfRangeException>(() => MockStates.Deal('i'));
    }

    [Fact]
    public void State_f_is_blocked_with_no_engine_run()
    {
        var vm = State('f');
        Assert.Null(vm.Odds);
        Assert.Equal(RunState.Blocked, vm.RunState);
        Assert.Equal("Finish the flop first (2 of 3 cards)", vm.Gate());
        Assert.Equal("Flop, incomplete", vm.StageText());
        Assert.Equal(ViewModel.Flop3, vm.SelectedSlot);
        Assert.Equal("Waiting for cards", vm.StatusText);
    }

    [Fact]
    public void Monte_carlo_runs_are_seeded_on_one_worker_and_repeat_exactly()
    {
        var setup = MockStates.Deal('b').ToSetup();
        var first = MockStates.Run(setup, monteCarlo: true);
        var second = MockStates.Run(setup, monteCarlo: true);
        Assert.Equal(first.Hands, second.Hands);
        Assert.Equal(first.Player.Outcome!.EquityPercent, second.Player.Outcome!.EquityPercent);
        Assert.True(first.IsComplete);
    }

    [Fact]
    public void Selected_slots_and_toggles_follow_the_design_notes_table()
    {
        Assert.Equal(ViewModel.Flop1, State('b').SelectedSlot);
        Assert.Equal(-1, State('c').SelectedSlot);
        Assert.Equal(ViewModel.Turn, MockStates.Deal('d').SelectedSlot);
        Assert.True(MockStates.Deal('d').KnownOn);
        Assert.False(MockStates.Deal('d').WithPartner);
        Assert.True(MockStates.Deal('e').WithPartner);
        Assert.Equal(3, MockStates.Deal('e').Opponents);
        Assert.Equal(0, MockStates.Deal('d').ToSetup().RandomOpponents);
    }

    [Theory]
    [InlineData("As", "", "", false, false, 0, "Pick your second hole card")]
    [InlineData("", "", "Kd 7d 3c", false, false, 2, "Pick your two hole cards")]
    [InlineData("As Ah", "Kd", "", true, false, 0, "Pick the known hand's two cards, or switch it off")]
    [InlineData("As Ah", "", "", true, true, 1, "Pick the partner's two cards, or switch it off")]
    [InlineData("As Ah", "Kd Kc", "", true, true, 0, "Partner mode needs at least one random opponent")]
    public void Gate_sentences_match_the_mock(string you, string known, string flop, bool knownOn, bool partner, int opps, string expected)
    {
        var slots = new Card?[ViewModel.SlotCount];
        var y = Card.ParseMany(you);
        var k = Card.ParseMany(known);
        var b = Card.ParseMany(flop);
        for (int i = 0; i < y.Length; i++)
        {
            slots[ViewModel.You1 + i] = y[i];
        }

        for (int i = 0; i < k.Length; i++)
        {
            slots[ViewModel.Known1 + i] = k[i];
        }

        for (int i = 0; i < b.Length; i++)
        {
            slots[ViewModel.Flop1 + i] = b[i];
        }

        var vm = new ViewModel { Slots = slots, KnownOn = knownOn, WithPartner = partner, Opponents = opps };
        Assert.Equal(expected, vm.Gate());
    }

    [Fact]
    public void River_without_a_turn_asks_for_the_turn()
    {
        var slots = new Card?[ViewModel.SlotCount];
        slots[ViewModel.You1] = Card.Parse("As");
        slots[ViewModel.You2] = Card.Parse("Ah");
        slots[ViewModel.Flop1] = Card.Parse("2c");
        slots[ViewModel.Flop2] = Card.Parse("3c");
        slots[ViewModel.Flop3] = Card.Parse("4c");
        slots[ViewModel.River] = Card.Parse("5c");
        Assert.Equal("Add the turn before the river", new ViewModel { Slots = slots, Opponents = 1 }.Gate());
    }

    [Fact]
    public void Turn_made_hand_is_the_best_of_the_six_card_subsets()
    {
        var hole = Card.ParseMany("Ah Kh");
        var board = Card.ParseMany("Qh Jh 2c Th");
        int rank = ViewModel.BestRank(hole, board);
        Assert.Equal("Royal Flush", HandNamer.Name(rank));
    }
}
