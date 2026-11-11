using PatsPokerPal.App.Ui;
using PatsPokerPal.Engine;
using Range = PatsPokerPal.Engine.Range;

namespace PatsPokerPal.App.Tests;

/// <summary>
/// The view model with an opponent range: both equities when a range is in effect and one when it isn't, the footer
/// text for a dual Monte Carlo run and for exact runs, the run key, the engine setup and the empty-range gate. The
/// odds are hand-built snapshots (positional constructor plus the dual init properties).
/// </summary>
public class ViewModelRangeTests
{
    private static readonly Range Tight = Range.Preset("Tight 10%");

    private static OddsSnapshot Snap(bool exact, bool complete, long hands = 1000, double equity = 50.5) => new(
        hands,
        1e6,
        exact,
        complete,
        SimulationMode.Single,
        new SeatResult(new CategoryDistribution(new double[9], Array.Empty<HandCategory>(), 0),
            new OutcomeStats(50, 1, 49, equity, exact ? 0 : 0.3), null),
        null,
        new CategoryDistribution(new double[9], Array.Empty<HandCategory>(), 0),
        null)
    {
        DealCount = exact ? hands : OddsEngine.ExactDealLimit + 1,
    };

    /// <summary>A dual snapshot as OddsEngine.Snapshot builds it: the top level mirrors vs-range, IsComplete needs
    /// both halves, DealCount is the larger.</summary>
    private static OddsSnapshot Dual(OddsSnapshot anyTwo, OddsSnapshot vsRange) => vsRange with
    {
        IsComplete = anyTwo.IsComplete && vsRange.IsComplete,
        AnyTwo = anyTwo,
        VsRange = vsRange,
        DealCount = Math.Max(anyTwo.DealCount, vsRange.DealCount),
    };

    private static ViewModel Deal(int opponents = 1, bool knownOn = false) => new()
    {
        Slots = Slots("Ah Jd", knownOn ? "Qc Qs" : ""),
        KnownOn = knownOn,
        Opponents = opponents,
        RunState = RunState.Running,
    };

    private static Card?[] Slots(string you, string known)
    {
        var slots = new Card?[ViewModel.SlotCount];
        var y = Card.ParseMany(you);
        var k = Card.ParseMany(known);
        for (int i = 0; i < y.Length; i++)
        {
            slots[ViewModel.You1 + i] = y[i];
        }

        for (int i = 0; i < k.Length; i++)
        {
            slots[ViewModel.Known1 + i] = k[i];
        }

        return slots;
    }

    private static readonly OddsSnapshot DualMonteCarlo =
        Dual(Snap(exact: false, complete: false, equity: 63.8), Snap(exact: false, complete: false, equity: 47.5));

    [Fact]
    public void Defaults_are_any_two_with_25_percent_bluffs_and_the_deck_tab()
    {
        var vm = new ViewModel();
        Assert.True(vm.OpponentRange.IsAnyTwo);
        Assert.Equal(25, vm.BluffPercent);
        Assert.False(vm.RangeTabOpen);
        Assert.Equal(-1, vm.HoverRangeCell);
        Assert.Equal(PointerDrag.None, vm.Drag);
        Assert.False(vm.UsesRange);
        Assert.Equal("Any two", vm.RangeLabel);
    }

    [Fact]
    public void Both_equities_with_a_range_and_one_without()
    {
        var ranged = Deal() with { OpponentRange = Tight, Odds = DualMonteCarlo };
        Assert.True(ranged.UsesRange);
        Assert.True(ranged.IsDual);
        Assert.Same(DualMonteCarlo.AnyTwo, ranged.AnyTwoOdds);
        Assert.Equal(63.8, ranged.AnyTwoOdds!.Player.Outcome!.EquityPercent);
        Assert.Equal(47.5, ranged.Odds!.Player.Outcome!.EquityPercent);
        Assert.Equal("vs their range + 25% bluffs", ranged.RangeHeadlineCaption);
        Assert.Equal("vs their range", (ranged with { BluffPercent = 0 }).RangeHeadlineCaption);
        Assert.Equal("vs their range + 100% bluffs", (ranged with { BluffPercent = 100 }).RangeHeadlineCaption);

        // Any two, heads-up, or no random opponents: the single-number view, whatever the snapshot holds.
        Assert.Null((ranged with { OpponentRange = Range.AnyTwo }).AnyTwoOdds);
        var headsUp = Deal(opponents: 3, knownOn: true) with { OpponentRange = Tight, Odds = DualMonteCarlo };
        Assert.True(headsUp.HeadsUp);
        Assert.False(headsUp.UsesRange);
        Assert.Null(headsUp.AnyTwoOdds);
        Assert.False(headsUp.IsDual);
        Assert.Null((Deal(opponents: 0) with { OpponentRange = Tight, Odds = DualMonteCarlo }).AnyTwoOdds);
    }

    [Fact]
    public void Range_label_and_header_follow_presets_and_custom_ranges()
    {
        var vm = Deal() with { OpponentRange = Tight };
        Assert.Equal("Tight", vm.RangeLabel);
        Assert.Equal(3, vm.RangePresetIndex);
        Assert.Equal("Tight · 134 combos · 10.1% of hands", vm.RangeHeaderText);
        Assert.Equal("Loose", (vm with { OpponentRange = Range.Preset("Loose 40%") }).RangeLabel);
        Assert.Equal("Standard", (vm with { OpponentRange = Range.Preset("Standard 25%") }).RangeLabel);

        var custom = vm with { OpponentRange = Tight.Without(HandClass.Parse("AA")) };
        Assert.Equal("Custom", custom.RangeLabel);
        Assert.True(custom.IsCustomRange);
        Assert.Equal(-1, custom.RangePresetIndex);
        Assert.Equal("Custom · 128 combos · 9.7% of hands", custom.RangeHeaderText);
        Assert.Equal("Any two · 1326 combos · 100.0% of hands", (vm with { OpponentRange = Range.AnyTwo }).RangeHeaderText);
    }

    [Fact]
    public void Dual_monte_carlo_footer_counts_both_runs()
    {
        var vm = Deal() with { OpponentRange = Tight, Odds = DualMonteCarlo };
        Assert.Equal("Hands simulated", vm.FooterHandsLabel);
        Assert.Equal("2 × 1,000", vm.FooterHandsValue);
        Assert.Equal("Speed", vm.FooterSpeedLabel);
        Assert.Equal("2 × 1.0M/s", vm.FooterSpeedValue);
        Assert.Equal("Monte Carlo ×2", vm.FooterMethodValue);

        // The same snapshot under Any two is the single run's footer.
        var single = vm with { OpponentRange = Range.AnyTwo };
        Assert.Equal("1,000", single.FooterHandsValue);
        Assert.Equal("1.0M/s", single.FooterSpeedValue);
        Assert.Equal("Monte Carlo", single.FooterMethodValue);
    }

    [Fact]
    public void Dual_exact_complete_footer_says_exact_with_no_prefix()
    {
        var odds = Dual(Snap(exact: true, complete: true, hands: 990), Snap(exact: true, complete: true, hands: 990));
        var vm = Deal() with { OpponentRange = Tight, Odds = odds };
        Assert.True(vm.IsDual);
        Assert.True(vm.IsExactComplete);
        Assert.False(vm.IsEnumerating);
        Assert.Equal("Exact", vm.FooterMethodValue);
        Assert.Equal("Deals enumerated", vm.FooterHandsLabel);
        Assert.Equal("990", vm.FooterHandsValue);
        Assert.Equal("Finished in", vm.FooterSpeedLabel);
        Assert.DoesNotContain("×", vm.FooterSpeedValue, StringComparison.Ordinal);
    }

    [Fact]
    public void An_exact_vs_range_half_beside_a_monte_carlo_any_two_half_reads_as_exact_complete()
    {
        // Two opponents on the turn: the range half is exact, the any-two half Monte Carlo and never complete, so
        // the top-level IsComplete stays false; the headline follows the range half.
        var odds = Dual(Snap(exact: false, complete: false, hands: 5000), Snap(exact: true, complete: true, hands: 990));
        Assert.False(odds.IsComplete);
        var vm = Deal(opponents: 2) with { OpponentRange = Tight, Odds = odds };
        Assert.True(vm.HeadlineComplete);
        Assert.True(vm.IsExactComplete);
        Assert.False(vm.IsEnumerating);
        Assert.Equal("Running", vm.StatusText);
        Assert.Equal("Exact", vm.FooterMethodValue);
        Assert.DoesNotContain("×", vm.FooterHandsValue, StringComparison.Ordinal);

        // Part-done range half: enumerating, with its own deal count (not the top level's larger one).
        var part = Dual(Snap(exact: false, complete: false, hands: 5000), Snap(exact: true, complete: false, hands: 495) with { DealCount = 990 });
        var enumerating = vm with { Odds = part };
        Assert.True(enumerating.IsEnumerating);
        Assert.Equal(495L, enumerating.ShownDeals); // 990 deals / 2! orderings of 2 opponents
    }

    [Fact]
    public void An_empty_range_gates_the_run_and_the_setup_carries_range_and_bluff()
    {
        var empty = Deal() with { OpponentRange = Range.Empty };
        Assert.Equal("Pick at least one hand in the opponent range", empty.Gate());
        Assert.Equal("Pick at least one hand in the opponent range", (new ViewModel { Opponents = 1, OpponentRange = Range.Empty }).Gate());

        // Nobody plays the range in heads-up or with no random opponents: no gate, and the setup stays valid.
        var headsUp = Deal(opponents: 3, knownOn: true) with { OpponentRange = Range.Empty };
        Assert.Null(headsUp.Gate());
        Assert.Null(headsUp.ToSetup().Validate());
        var solo = Deal(opponents: 0) with { OpponentRange = Range.Empty };
        Assert.Null(solo.Gate());
        Assert.Null(solo.ToSetup().Validate());

        var setup = (Deal() with { OpponentRange = Tight, BluffPercent = 40 }).ToSetup();
        Assert.Equal(Tight, setup.OpponentRange);
        Assert.Equal(40, setup.BluffPercent);
        Assert.True(setup.HasOpponentRange);
        Assert.Null(setup.Validate());
        Assert.Null(Deal().ToSetup().OpponentRange); // any two: no range
    }

    [Fact]
    public void Deal_key_changes_on_preset_cell_and_bluff_but_not_on_tab_or_hover()
    {
        var any = Deal();
        var tight = any with { OpponentRange = Tight };
        Assert.NotEqual(any.DealKey, tight.DealKey);
        Assert.NotEqual(tight.DealKey, (tight with { OpponentRange = Tight.Toggle(HandClass.Parse("AA")) }).DealKey);
        Assert.NotEqual(tight.DealKey, (tight with { BluffPercent = 30 }).DealKey);
        Assert.Equal(tight.DealKey, (tight with { RangeTabOpen = true, HoverRangeCell = 5, Drag = PointerDrag.PaintAdd }).DealKey);

        // Under Any two (or with nobody playing the range) the bluff share doesn't touch the run.
        Assert.Equal(any.DealKey, (any with { BluffPercent = 60 }).DealKey);
        var headsUp = Deal(opponents: 3, knownOn: true);
        Assert.Equal(headsUp.DealKey, (headsUp with { OpponentRange = Tight }).DealKey);
    }
}
