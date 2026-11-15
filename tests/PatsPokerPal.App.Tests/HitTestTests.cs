using PatsPokerPal.App.Ui;
using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Tests;

/// <summary>Window pixels back to the 1280×800 space, and the scene's hit regions resolving every slot and deck cell.</summary>
public class HitTestTests
{
    private static readonly Suit[] DeckRows = [Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs];

    private static Scene SceneOf(ViewModel vm) => new SceneBuilder(RepoPaths.LoadedFonts).BuildScene(vm);

    // float scale (0.9f, 1.35f) round-trips within a few ULPs of 640/400; 0.01 px is far below one pixel.
    private const double Tolerance = 0.01;

    [Fact]
    public void Window_centre_maps_to_the_virtual_centre_at_1152x720()
    {
        var fit = WindowLayout.Fit(1152, 720);
        Assert.True(fit.TryToVirtual(576, 360, out float vx, out float vy));
        Assert.Equal(640, vx, Tolerance);
        Assert.Equal(400, vy, Tolerance);

        Assert.True(fit.TryToVirtual(0, 0, out float x0, out float y0));
        Assert.Equal(0, x0, Tolerance);
        Assert.Equal(0, y0, Tolerance);
    }

    [Fact]
    public void Window_points_map_through_scale_and_offset_at_1920x1080()
    {
        var fit = WindowLayout.Fit(1920, 1080);
        Assert.True(fit.TryToVirtual(96 + 1.35f * 640, 540, out float vx, out float vy));
        Assert.Equal(640, vx, Tolerance);
        Assert.Equal(400, vy, Tolerance);

        // A deck cell centre round-trips through X/Y and back.
        var cell = Layout.DeckCell(2, 5);
        Assert.True(fit.TryToVirtual(fit.X(cell.CentreX), fit.Y(cell.CentreY), out float cx, out float cy));
        Assert.Equal(cell.CentreX, cx, Tolerance);
        Assert.Equal(cell.CentreY, cy, Tolerance);
    }

    [Theory]
    [InlineData(50, 500)]
    [InlineData(1870, 500)]
    [InlineData(95, 10)]
    [InlineData(1825, 1000)]
    public void Points_in_the_bands_at_1920x1080_are_ignored(int px, int py)
    {
        Assert.False(WindowLayout.Fit(1920, 1080).TryToVirtual(px, py, out _, out _));
    }

    [Fact]
    public void Points_outside_the_window_are_ignored()
    {
        var fit = WindowLayout.Fit(1280, 800);
        Assert.False(fit.TryToVirtual(-1, 10, out _, out _));
        Assert.False(fit.TryToVirtual(10, 800, out _, out _));
        Assert.False(fit.TryToVirtual(1280, 10, out _, out _));
        Assert.True(fit.TryToVirtual(1279.5f, 799.5f, out _, out _));
    }

    [Fact]
    public void Every_slot_centre_resolves_to_its_slot_with_the_known_hand_on()
    {
        var vm = MockStates.Deal('d'); // known hand on
        var scene = SceneOf(vm);
        for (int i = 0; i < ViewModel.SlotCount; i++)
        {
            var r = Layout.Slots[i];
            Assert.Equal(new HitTarget(HitKind.Slot, i), scene.HitAt(r.CentreX, r.CentreY));
        }
    }

    [Fact]
    public void Known_slot_centres_hit_the_add_known_button_when_the_hand_is_off()
    {
        var scene = SceneOf(MockStates.Deal('a'));
        foreach (int i in new[] { ViewModel.Known1, ViewModel.Known2 })
        {
            var r = Layout.Slots[i];
            Assert.Equal(HitKind.AddKnown, scene.HitAt(r.CentreX, r.CentreY).Kind);
        }

        Assert.DoesNotContain(scene.Hits, h => h.Target.Kind == HitKind.Slot && h.Target.Index is ViewModel.Known1 or ViewModel.Known2);
        Assert.DoesNotContain(scene.Hits, h => h.Target.Kind is HitKind.Against or HitKind.With);

        // The other seven slots still resolve.
        foreach (int i in InputController.Order(knownOn: false))
        {
            var r = Layout.Slots[i];
            Assert.Equal(new HitTarget(HitKind.Slot, i), scene.HitAt(r.CentreX, r.CentreY));
        }
    }

    [Theory]
    [InlineData('a')]
    [InlineData('d')]
    public void All_52_deck_cell_centres_resolve_to_their_card(char state)
    {
        var scene = SceneOf(MockStates.Deal(state));
        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 13; column++)
            {
                var card = new Card(Card.MaxRank - column, DeckRows[row]);
                var cell = Layout.DeckCell(row, column);
                Assert.Equal(new HitTarget(HitKind.DeckCard, card.Index), scene.HitAt(cell.CentreX, cell.CentreY));
            }
        }

        Assert.Equal(52, scene.Hits.Count(h => h.Target.Kind == HitKind.DeckCard));
        Assert.Equal(HitKind.DeckCard, scene.HitAt(Layout.DeckGridX, Layout.DeckGridY).Kind); // top-left edge is inside
        Assert.Equal(HitKind.None, scene.HitAt(Layout.DeckGridX + Layout.DeckCellWidth + 1, Layout.DeckGridY + 10).Kind); // gap
    }

    [Fact]
    public void Stepper_and_pip_regions_exist_only_outside_heads_up()
    {
        var single = SceneOf(MockStates.Deal('b'));
        Assert.Single(single.Hits, h => h.Target.Kind == HitKind.OpponentMinus);
        Assert.Single(single.Hits, h => h.Target.Kind == HitKind.OpponentPlus);
        var pips = single.Hits.Where(h => h.Target.Kind == HitKind.Pip).Select(h => h.Target.Index).ToArray();
        Assert.Equal("1,2,3,4,5,6,7,8,9", string.Join(",", pips));

        var headsUp = SceneOf(MockStates.Deal('d'));
        Assert.DoesNotContain(headsUp.Hits, h => h.Target.Kind is HitKind.OpponentMinus or HitKind.OpponentPlus or HitKind.Pip);
        Assert.Single(headsUp.Hits, h => h.Target.Kind == HitKind.Against);
        Assert.Single(headsUp.Hits, h => h.Target.Kind == HitKind.With);
        Assert.Single(headsUp.Hits, h => h.Target.Kind == HitKind.KnownSwitch);
    }

    [Fact]
    public void Run_stop_region_exists_only_while_the_button_is_enabled()
    {
        Assert.DoesNotContain(SceneOf(MockStates.Deal('f')).Hits, h => h.Target.Kind == HitKind.RunStop); // blocked
        Assert.DoesNotContain(SceneOf(MockStates.Deal('c')).Hits, h => h.Target.Kind == HitKind.RunStop); // exact, finished
        Assert.Single(SceneOf(MockStates.Deal('b')).Hits, h => h.Target.Kind == HitKind.RunStop); // running
        Assert.Single(SceneOf(MockStates.Deal('b') with { RunState = RunState.Paused }).Hits, h => h.Target.Kind == HitKind.RunStop);
    }

    [Fact]
    public void Clear_buttons_are_hit_testable()
    {
        // Card / Board / All at x 480 / 568 / 656, y 298, 84×36 (clear-mock shape.md). Board is disabled in state b
        // but keeps its region: the click is ignored by the input rules, it doesn't fall through.
        var scene = SceneOf(MockStates.Deal('b'));
        var expected = new[]
        {
            (HitKind.ClearCard, new RectF(480, 298, 84, 36)),
            (HitKind.ClearBoard, new RectF(568, 298, 84, 36)),
            (HitKind.ClearAll, new RectF(656, 298, 84, 36)),
        };
        foreach (var (kind, rect) in expected)
        {
            var hit = Assert.Single(scene.Hits, h => h.Target.Kind == kind);
            Assert.Equal(rect, hit.Rect);
            Assert.Equal(kind, scene.HitAt(rect.CentreX, rect.CentreY).Kind);
        }

        Assert.Equal(Layout.LeftInnerRight, expected[2].Item2.Right);
    }

    [Fact]
    public void A_hovered_filled_slot_puts_its_clear_button_on_top()
    {
        var vm = MockStates.Deal('b') with { HoverSlot = ViewModel.You1 };
        var r = Layout.Slots[ViewModel.You1];
        var scene = SceneOf(vm);
        // The ✕ (20×20 at right − 12, top − 8) overlaps the slot's top-right corner; the later region wins there.
        Assert.Equal(new HitTarget(HitKind.SlotClear, ViewModel.You1), scene.HitAt(r.Right - 2, r.Y + 2));
        Assert.Equal(new HitTarget(HitKind.Slot, ViewModel.You1), scene.HitAt(r.CentreX, r.CentreY));
        Assert.DoesNotContain(SceneOf(MockStates.Deal('b')).Hits, h => h.Target.Kind == HitKind.SlotClear);
    }

    [Fact]
    public void All_169_range_cells_resolve_from_their_centre_at_1280x800_and_1920x1080()
    {
        var scene = SceneOf(MockStates.Deal('h')); // range tab open
        var fit = WindowLayout.Fit(1920, 1080);
        for (int row = 0; row < 13; row++)
        {
            for (int column = 0; column < 13; column++)
            {
                var expected = new HitTarget(HitKind.RangeCell, HandClass.FromGrid(row, column).Index);
                var cell = Layout.RangeCell(row, column);
                Assert.Equal(expected, scene.HitAt(cell.CentreX, cell.CentreY));

                Assert.True(fit.TryToVirtual(fit.X(cell.CentreX), fit.Y(cell.CentreY), out float vx, out float vy));
                Assert.Equal(expected, scene.HitAt(vx, vy));
            }
        }

        Assert.Equal(169, scene.Hits.Count(h => h.Target.Kind == HitKind.RangeCell));
        Assert.Equal(169, scene.Hits.Where(h => h.Target.Kind == HitKind.RangeCell).Select(h => h.Target.Index).Distinct().Count());
        Assert.DoesNotContain(scene.Hits, h => h.Target.Kind == HitKind.DeckCard);
        Assert.Equal(HitKind.None, scene.HitAt(Layout.RangeGridX + Layout.RangeCellWidth + 1, Layout.RangeGridY + 8).Kind); // gap

        // Done goes back to the deck; the side column's presets are clickable.
        Assert.Equal(2, scene.Hits.Count(h => h.Target.Kind == HitKind.DeckTab)); // the Deck tab and Done
        Assert.Equal(new[] { 0, 1, 2, 3 }, scene.Hits.Where(h => h.Target.Kind == HitKind.RangePreset && h.Rect.X >= Layout.RangeSideX)
            .Select(h => h.Target.Index).ToArray());
    }

    [Fact]
    public void The_odds_feel_switch_resolves_from_its_centre_above_the_side_column_presets()
    {
        var scene = SceneOf(MockStates.Deal('h')); // range tab open
        var segments = scene.Hits.Where(h => h.Target.Kind == HitKind.PresetStyle).ToList();
        Assert.Equal(new[] { 0, 1 }, segments.Select(h => h.Target.Index).ToArray());

        float presetsTop = scene.Hits.Where(h => h.Target.Kind == HitKind.RangePreset && h.Rect.X >= Layout.RangeSideX)
            .Min(h => h.Rect.Y);
        foreach (var h in segments)
        {
            Assert.True(h.Rect.X >= Layout.RangeSideX, $"segment {h.Target.Index} starts left of the side column");
            Assert.True(h.Rect.Right <= Layout.RangeSideX + Layout.RangeSideWidth);
            Assert.True(h.Rect.Bottom <= presetsTop, $"segment {h.Target.Index} overlaps the preset buttons");
            Assert.Equal(h.Target, scene.HitAt(h.Rect.CentreX, h.Rect.CentreY));
        }

        // Odds on the left, Feel on the right.
        Assert.True(segments[0].Rect.Right <= segments[1].Rect.X);
    }

    [Fact]
    public void Range_strip_has_presets_edit_and_21_slider_bands_with_a_range_set()
    {
        var scene = SceneOf(MockStates.Deal('g'));
        Assert.Equal(new[] { 0, 1, 2, 3 }, scene.Hits.Where(h => h.Target.Kind == HitKind.RangePreset).Select(h => h.Target.Index).ToArray());
        Assert.Contains(scene.Hits, h => h.Target.Kind == HitKind.RangeTab);
        Assert.Contains(scene.Hits, h => h.Target.Kind == HitKind.DeckTab);

        var bands = scene.Hits.Where(h => h.Target.Kind == HitKind.BluffSlider).ToList();
        Assert.Equal(21, bands.Count);
        Assert.Equal(Enumerable.Range(0, 21).Select(k => k * 5).ToArray(), bands.Select(b => b.Target.Index).ToArray());
        foreach (var band in bands)
        {
            Assert.Equal(band.Target, scene.HitAt(band.Rect.CentreX, band.Rect.CentreY));
        }

        // The bands tile the 96 px track with no gaps: the ends are 2.4 px half-bands, the rest 4.8 px.
        Assert.Equal(Layout.BluffSliderWidth, bands.Sum(b => b.Rect.W), 3);
        Assert.Equal(2.4f, bands[0].Rect.W, 3);
        Assert.Equal(4.8f, bands[10].Rect.W, 3);
        Assert.Equal(new HitTarget(HitKind.BluffSlider, 25), scene.HitAt(bands[0].Rect.X + 0.25f * Layout.BluffSliderWidth, bands[0].Rect.CentreY));
    }

    [Fact]
    public void Range_strip_takes_no_input_in_heads_up_and_the_slider_none_under_any_two()
    {
        var headsUp = SceneOf(MockStates.Deal('d'));
        Assert.DoesNotContain(headsUp.Hits, h => h.Target.Kind is HitKind.RangePreset or HitKind.BluffSlider);

        var anyTwo = SceneOf(MockStates.Deal('b'));
        Assert.Equal(4, anyTwo.Hits.Count(h => h.Target.Kind == HitKind.RangePreset));
        Assert.DoesNotContain(anyTwo.Hits, h => h.Target.Kind == HitKind.BluffSlider);

        // The Deck | Opponent range tabs take clicks on the deck tab.
        var deckTab = Assert.Single(anyTwo.Hits, h => h.Target.Kind == HitKind.DeckTab);
        var rangeTabs = anyTwo.Hits.Where(h => h.Target.Kind == HitKind.RangeTab).ToList();
        Assert.Equal(2, rangeTabs.Count); // the Edit pill and the Opponent range tab
        Assert.Equal(HitKind.DeckTab, anyTwo.HitAt(deckTab.Rect.CentreX, deckTab.Rect.CentreY).Kind);
        Assert.All(rangeTabs, t => Assert.Equal(HitKind.RangeTab, anyTwo.HitAt(t.Rect.CentreX, t.Rect.CentreY).Kind));
    }

    [Fact]
    public void Build_scene_is_deterministic_and_matches_build()
    {
        var vm = BuiltStates.Get('e');
        var builder = new SceneBuilder(RepoPaths.LoadedFonts);
        var first = builder.BuildScene(vm);
        var second = builder.BuildScene(vm);
        Assert.True(first.Ops.SequenceEqual(second.Ops));
        Assert.True(first.Hits.SequenceEqual(second.Hits));
        Assert.True(builder.Build(vm).SequenceEqual(first.Ops));
    }
}
