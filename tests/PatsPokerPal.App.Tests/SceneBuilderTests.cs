using System.Text.RegularExpressions;
using PatsPokerPal.App.Ui;
using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Tests;

/// <summary>Rendering is a pure function of the view model: draw ops only, no Yak2D, and the draw-time states.</summary>
public class SceneBuilderTests
{
    private static IReadOnlyList<DrawOp> Build(ViewModel vm) => new SceneBuilder(RepoPaths.LoadedFonts).Build(vm);

    private static bool Near(float a, float b) => MathF.Abs(a - b) < 0.001f;

    private static bool Same(RectF a, RectF b) => Near(a.X, b.X) && Near(a.Y, b.Y) && Near(a.W, b.W) && Near(a.H, b.H);

    [Theory]
    [InlineData('a')]
    [InlineData('b')]
    [InlineData('c')]
    [InlineData('d')]
    [InlineData('e')]
    [InlineData('f')]
    [InlineData('g')]
    [InlineData('h')]
    public void Every_state_builds_the_same_ops_twice_and_stays_in_the_virtual_frame(char state)
    {
        var vm = BuiltStates.Get(state);
        var first = Build(vm);
        var second = Build(vm);
        Assert.True(first.Count > 100);
        Assert.True(first.SequenceEqual(second), "SceneBuilder.Build must be deterministic for one view model");

        var atlas = RepoPaths.LoadedAtlas;
        foreach (var op in first)
        {
            RectF? r = op switch
            {
                RectOp x => x.Rect,
                RoundedRectOp x => x.Rect,
                OutlineOp x => x.Rect,
                SpriteOp x => x.Rect,
                _ => null,
            };
            if (r is { } rect)
            {
                Assert.True(rect.X >= 0 && rect.Y >= 0 && rect.Right <= 1280 && rect.Bottom <= 800, $"{op} is off the frame");
            }

            if (op is SpriteOp sprite)
            {
                Assert.True(atlas.TryGet(sprite.Key, out _), "unknown atlas key " + sprite.Key);
            }

            if (op is TextOp text)
            {
                Assert.True(text.X >= 0 && text.X <= 1280 && text.Y >= 0 && text.Y + text.LineHeight <= 800, $"{op} is off the frame");
            }
        }
    }

    [Fact]
    public void Selected_empty_slot_draws_the_ring_glow_and_next_card_label()
    {
        var vm = MockStates.Deal('f'); // Flop 3 selected and empty
        var ops = Build(vm);
        var slot = Layout.Slots[ViewModel.Flop3];

        var ring = Assert.Single(ops.OfType<OutlineOp>(), o => Same(o.Rect, slot.Inflate(5)));
        Assert.Equal(2f, ring.Thickness);
        Assert.Equal(12f, ring.Radius);
        Assert.Equal(Theme.You, ring.Colour);

        var glow = Assert.Single(ops.OfType<OutlineOp>(), o => Same(o.Rect, slot.Inflate(9)));
        Assert.Equal(4f, glow.Thickness);
        Assert.Equal(0.18f, glow.Colour.A, 4);
        Assert.Equal(Theme.You.WithAlpha(0), glow.Colour.WithAlpha(0));

        var label = Assert.Single(ops.OfType<TextOp>(), t => t.Text == "next card");
        Assert.Equal(Theme.YouHi, label.Colour);
        Assert.Equal(Align.Centre, label.Align);
        Assert.Equal(slot.CentreX, label.X);
    }

    [Fact]
    public void Used_deck_cells_are_flat_with_lifted_suit_colours_and_owner_dots()
    {
        var ops = Build(MockStates.Deal('d')); // you Ah Kh, known Qc Qs, board Jh 7h 2c

        // A♥: row ♥ (1), column A (0); owned by you.
        var cell = Layout.DeckCell(1, 0);
        Assert.Contains(ops.OfType<RoundedRectOp>(), o => Same(o.Rect, cell) && o.Colour == Theme.Used);
        var rank = Assert.Single(ops.OfType<TextOp>(), t => t.Text == "A" && Near(t.X, cell.X + 6) && Near(t.Y, cell.Y + 2));
        Assert.Equal(Theme.UsedHeart, rank.Colour);
        Assert.Equal(Theme.UsedRank, rank.Style);
        Assert.Contains(ops.OfType<SpriteOp>(), s => s.Key == "suitmask/h/20" && Same(s.Rect, new RectF(cell.Right - 25, cell.Bottom - 25, 20, 20))
            && s.Tint == Theme.UsedHeart);
        Assert.Contains(ops.OfType<RoundedRectOp>(), o => Same(o.Rect, new RectF(cell.X + 6, cell.Bottom - 14, 8, 8)) && o.Colour == Theme.You);

        // Q♠ (known hand): the spade glyph at 30%, a pink dot.
        var qs = Layout.DeckCell(0, 2);
        Assert.Contains(ops.OfType<SpriteOp>(), s => s.Key == "suitmask/s/20" && Same(s.Rect, new RectF(qs.Right - 25, qs.Bottom - 25, 20, 20))
            && Near(s.Tint.A, 0.30f));
        Assert.Contains(ops.OfType<RoundedRectOp>(), o => Same(o.Rect, new RectF(qs.X + 6, qs.Bottom - 14, 8, 8)) && o.Colour == Theme.Known);

        // 2♣ (board): white dot. 10♦ is free: its deck face sprite.
        var twoClubs = Layout.DeckCell(3, 12);
        Assert.Contains(ops.OfType<RoundedRectOp>(), o => Same(o.Rect, new RectF(twoClubs.X + 6, twoClubs.Bottom - 14, 8, 8)) && o.Colour == Theme.BoardOwner);
        Assert.Contains(ops.OfType<SpriteOp>(), s => s.Key == "deck/Td" && Same(s.Rect, Layout.DeckCell(2, 4)));
        Assert.DoesNotContain(ops.OfType<SpriteOp>(), s => s.Key == "deck/Ah");
    }

    [Fact]
    public void Partner_cards_get_teal_owner_dots()
    {
        var ops = Build(MockStates.Deal('e')); // partner Ad Qd
        var ad = Layout.DeckCell(2, 0);
        Assert.Contains(ops.OfType<RoundedRectOp>(), o => Same(o.Rect, new RectF(ad.X + 6, ad.Bottom - 14, 8, 8)) && o.Colour == Theme.Partner);
    }

    [Fact]
    public void Hovered_deck_card_lifts_2px_with_an_accent_outline()
    {
        var vm = MockStates.Deal('c') with { HoverDeckCard = Card.Parse("2c") };
        var ops = Build(vm);
        var lifted = Layout.DeckCell(3, 12).Offset(0, -2);
        Assert.Contains(ops.OfType<SpriteOp>(), s => s.Key == "deck/2c" && Same(s.Rect, lifted));
        var outline = Assert.Single(ops.OfType<OutlineOp>(), o => Same(o.Rect, lifted.Inflate(2)));
        Assert.Equal(2f, outline.Thickness);
        Assert.Equal(Theme.You, outline.Colour);
    }

    [Fact]
    public void Hovered_empty_slot_uses_the_hover_sprite_and_filled_hover_shows_the_clear_button()
    {
        var vm = MockStates.Deal('f') with { HoverSlot = ViewModel.River };
        var ops = Build(vm);
        Assert.Contains(ops.OfType<SpriteOp>(), s => s.Key == "slot_empty_hover" && Same(s.Rect, Layout.Slots[ViewModel.River]));

        var filled = Build(MockStates.Deal('f') with { HoverSlot = ViewModel.You1 });
        Assert.Contains(filled.OfType<TextOp>(), t => t.Text == "✕");
        Assert.Contains(filled.OfType<SpriteOp>(), s => s.Key == "slot/Ts" && Same(s.Rect, Layout.Slots[ViewModel.You1]));
    }

    [Fact]
    public void Off_known_hand_slots_draw_at_35_percent()
    {
        var ops = Build(MockStates.Deal('c'));
        var known = Assert.Single(ops.OfType<SpriteOp>(), s => s.Key == "slot_empty" && Same(s.Rect, Layout.Slots[ViewModel.Known1]));
        Assert.Equal(0.35f, known.Tint.A, 4);
        Assert.Contains(ops.OfType<TextOp>(), t => t.Text == "+ Known hand");
    }

    [Fact]
    public void Blocked_state_shows_the_gate_sentence_twice_and_a_ghost_table()
    {
        var ops = Build(BuiltStates.Get('f'));
        Assert.Contains(ops.OfType<TextOp>(), t => t.Text == "Finish the flop first (2 of 3 cards)" && t.Style == Theme.EmptyBig);
        Assert.Contains(ops.OfType<TextOp>(), t => t.Text == "▲ Finish the flop first (2 of 3 cards)");
        Assert.Contains(ops.OfType<SpriteOp>(), s => s.Key == "suitmask/s/40" && s.Tint == Theme.BorderStrong);
        var dashes = ops.OfType<TextOp>().Where(t => t.Text == "—").ToList();
        Assert.Equal(2 * 9 + 2, dashes.Count); // You and Avg opp. columns, 9 rows + "Most likely"
        Assert.All(dashes, d => Assert.True(d.Colour.A <= 0.35f + 1e-4f));
        Assert.DoesNotContain(ops.OfType<TextOp>(), t => t.Text == "Hands simulated");
        Assert.Contains(ops.OfType<TextOp>(), t => t.Text == "Waiting for cards");
    }

    [Fact]
    public void Partner_mode_draws_team_you_and_partner_blocks_and_three_columns()
    {
        var ops = Build(BuiltStates.Get('e'));
        var texts = ops.OfType<TextOp>().ToList();
        Assert.Contains(texts, t => t.Text == "Team" && t.Style == Theme.EqName);
        Assert.Contains(texts, t => t.Text == "You" && t.Style == Theme.EqName);
        Assert.Contains(texts, t => t.Text == "Partner" && t.Style == Theme.EqName);
        Assert.Single(texts, t => t.Style == Theme.Headline);
        Assert.Equal(2, texts.Count(t => t.Style == Theme.Secondary));
        Assert.Contains(texts, t => t.Text == "Avg opp." && t.Style == Theme.TableHead);
        Assert.Contains(texts, t => t.Text == "Running");
        Assert.Contains(texts, t => t.Text == "■ Stop");
    }

    [Fact]
    public void Exact_state_shows_the_exact_footer_and_a_disabled_run_button()
    {
        var ops = Build(BuiltStates.Get('c'));
        var texts = ops.OfType<TextOp>().ToList();
        Assert.Contains(texts, t => t.Text == "Deals enumerated");
        Assert.Contains(texts, t => t.Text == "446,985");
        Assert.Contains(texts, t => t.Text == "Exact");
        Assert.Contains(texts, t => t.Text == "Exact · finished");
        var run = Assert.Single(texts, t => t.Text == "▶ Run");
        Assert.Equal(0.40f, run.Colour.A, 3);
        Assert.Contains(texts, t => t.Text == "Pair of Kings (A Q 9 kickers)");
    }

    [Fact]
    public void Idle_entry_shows_the_placeholder_with_a_plain_border()
    {
        var ops = Build(MockStates.Deal('f'));
        Assert.Contains(ops.OfType<TextOp>(), t => t.Text.StartsWith("Type cards into Flop 3", StringComparison.Ordinal) && t.Colour == Theme.Text3);
        Assert.DoesNotContain(ops.OfType<OutlineOp>(), o => o.Colour == Theme.Error);
    }

    [Fact]
    public void Entry_with_a_typed_buffer_shows_the_text_a_caret_and_an_accent_border()
    {
        var ops = Build(MockStates.Deal('b') with { TypedBuffer = "10" });
        var text = Assert.Single(ops.OfType<TextOp>(), t => t.Text == "10" && t.Style == Theme.Entry);
        Assert.Equal(Theme.Text, text.Colour);
        Assert.DoesNotContain(ops.OfType<TextOp>(), t => t.Text.StartsWith("Type cards into", StringComparison.Ordinal));

        // The entry border: a 1 px ring, 36 tall, at the deck head row, in the accent colour.
        Assert.Contains(ops.OfType<OutlineOp>(), o => o.Colour == Theme.You && Near(o.Rect.Y, Layout.DeckHeadY)
            && Near(o.Rect.H, Layout.DeckHeadHeight) && Near(o.Thickness, 1) && Near(o.Rect.Right, Layout.LeftInnerRight));

        // The caret: a 1 px accent bar just after the text.
        Assert.Contains(ops.OfType<RectOp>(), r => r.Colour == Theme.You && Near(r.Rect.W, 1) && r.Rect.X > text.X
            && r.Rect.Y > Layout.DeckHeadY && r.Rect.Bottom < Layout.DeckHeadY + Layout.DeckHeadHeight);
    }

    [Fact]
    public void Entry_with_an_error_shows_the_message_in_error_text_with_a_red_border()
    {
        var ops = Build(MockStates.Deal('b') with { EntryError = "A♠ is already in use", EntryErrorUntil = 2 });
        var message = Assert.Single(ops.OfType<TextOp>(), t => t.Text == "A♠ is already in use");
        Assert.Equal(Theme.ErrorText, message.Colour);
        Assert.Equal(Theme.Entry, message.Style);
        var border = Assert.Single(ops.OfType<OutlineOp>(), o => o.Colour == Theme.Error);
        Assert.True(Near(border.Rect.Y, Layout.DeckHeadY) && Near(border.Rect.H, Layout.DeckHeadHeight) && Near(border.Rect.Right, Layout.LeftInnerRight));
        Assert.DoesNotContain(ops.OfType<TextOp>(), t => t.Text.StartsWith("Type cards into", StringComparison.Ordinal));
    }

    [Fact]
    public void Most_likely_cell_is_bold_in_the_column_colour_on_a_12_percent_pill()
    {
        var ops = Build(BuiltStates.Get('c'));
        // You: 100% Pair.
        Assert.Contains(ops.OfType<TextOp>(), t => t.Text == "100.0" && t.Style == Theme.CellValueTop && t.Colour == Theme.You);
        Assert.Contains(ops.OfType<RoundedRectOp>(), o => o.Colour == Theme.You.WithAlpha(0.12f));
        Assert.Contains(ops.OfType<TextOp>(), t => t.Text == "Pair" && t.Style == Theme.LikelyValue && t.Colour == Theme.You);
    }

    private static bool IsPercentStyle(TextStyle s) =>
        s == Theme.Headline || s == Theme.Secondary || s == Theme.Margin || s == Theme.Legend
        || s == Theme.CellValue || s == Theme.CellValueTop || s == Theme.AltValue || s == Theme.RangeCount;

    [Theory]
    [InlineData('a')]
    [InlineData('b')]
    [InlineData('c')]
    [InlineData('d')]
    [InlineData('e')]
    [InlineData('f')]
    [InlineData('g')]
    [InlineData('h')]
    public void No_percentage_text_has_two_decimals(char state)
    {
        var percentTexts = Build(BuiltStates.Get(state)).OfType<TextOp>().Where(t => IsPercentStyle(t.Style)).ToList();
        Assert.DoesNotContain(percentTexts, t => Regex.IsMatch(t.Text, @"\d\.\d\d"));
        if (state != 'f') // f is blocked: no odds, so no percentages to see
        {
            Assert.Contains(percentTexts, t => Regex.IsMatch(t.Text, @"^\d+\.\d%$"));
        }
    }

    [Fact]
    public void Exact_part_done_run_is_dimmed_with_progress_and_elapsed()
    {
        var done = BuiltStates.Get('d'); // heads-up, exact over 990 runouts
        var vm = done with { RunState = RunState.Running, Odds = done.Odds! with { IsComplete = false, Hands = 495 } };
        var texts = Build(vm).OfType<TextOp>().ToList();

        // Heads-up draws two big blocks (you and the known hand): both headline values are dimmed.
        var headlines = texts.Where(t => t.Style == Theme.Headline).ToList();
        Assert.Equal(2, headlines.Count);
        Assert.All(headlines, t => Assert.Equal(Theme.Text3, t.Colour));
        Assert.DoesNotContain(texts, t => t.Text.StartsWith('±'));
        Assert.Contains(texts, t => t.Style == Theme.Margin && t.Text == "50%");
        Assert.Contains(texts, t => t.Text == "Elapsed");
        Assert.DoesNotContain(texts, t => t.Text == "Finished in");
        Assert.Contains(texts, t => t.Text == "Runouts enumerated");
        Assert.Contains(texts, t => t.Text == "495 / 990");
        Assert.Contains(texts, t => t.Text == "Exact");
        Assert.Contains(texts, t => t.Text == "Enumerating");
        Assert.Contains(texts, t => t.Text == "■ Stop");
        var legend = texts.Where(t => t.Style == Theme.Legend).ToList();
        Assert.NotEmpty(legend);
        Assert.All(legend, t => Assert.Equal(Theme.Text3, t.Colour));
    }

    [Fact]
    public void State_g_draws_both_equities_the_range_column_and_the_dual_footer()
    {
        var texts = Build(BuiltStates.Get('g')).OfType<TextOp>().ToList();
        Assert.Contains(texts, t => t.Text == "vs any two cards" && t.Style == Theme.AltCaption);
        Assert.Contains(texts, t => t.Text == "vs their range + 25% bluffs" && t.Style == Theme.AltCaption);
        Assert.Contains(texts, t => t.Text == "bar: vs their range");
        Assert.DoesNotContain(texts, t => t.Text == "equity" && t.Style == Theme.LegendLabel);
        Assert.Contains(texts, t => t.Text == "Opp. range" && t.Style == Theme.TableHead);
        Assert.DoesNotContain(texts, t => t.Text == "Avg opp.");
        Assert.Contains(texts, t => t.Text == "Monte Carlo ×2");
        Assert.Contains(texts, t => t.Style == Theme.FooterValue && t.Text.StartsWith("2 × ", StringComparison.Ordinal));

        var headline = Assert.Single(texts, t => t.Style == Theme.Headline);
        var alt = Assert.Single(texts, t => t.Style == Theme.AltValue);
        Assert.Matches(@"^\d+\.\d%$", alt.Text);
        Assert.Equal(Theme.Text2, alt.Colour);
        Assert.True(alt.X < headline.X, "the any-two figure sits left of the headline");

        // The strip: Tight lit, the slider live at 25%.
        Assert.Contains(texts, t => t.Text == "Tight" && t.Style == Theme.Medium12);
        Assert.Contains(texts, t => t.Text == "Edit");
        var bluff = Assert.Single(texts, t => t.Style == Theme.Bluff);
        Assert.Equal("25%", bluff.Text);
        Assert.Equal(1f, bluff.Colour.A, 3);
    }

    [Fact]
    public void State_h_draws_the_range_editor_instead_of_the_deck()
    {
        var ops = Build(BuiltStates.Get('h'));
        var texts = ops.OfType<TextOp>().ToList();
        Assert.Contains(texts, t => t.Text == "Done");
        var label = Assert.Single(texts, t => t.Text == "Tight" && t.Style == Theme.Button13);
        var rest = Assert.Single(texts, t => t.Text == " · 134 combos · 10.1% of hands");
        Assert.Equal(Theme.Text, label.Colour);
        Assert.Equal(Theme.Text2, rest.Colour);
        Assert.True(rest.X > label.X);
        Assert.Contains(texts, t => t.Text == "134 combos · 10.1%" && t.Style == Theme.RangeCount);
        Assert.DoesNotContain(texts, t => t.Text.StartsWith("Type cards into", StringComparison.Ordinal));
        Assert.DoesNotContain(ops.OfType<SpriteOp>(), s => s.Key.StartsWith("deck/", StringComparison.Ordinal));

        // Lit cells: one 36×16 slate rect per class in the range, with the class name in the bold bg-coloured style.
        var tight = PatsPokerPal.Engine.Range.Preset("Tight 10%");
        var lit = ops.OfType<RoundedRectOp>().Where(o => o.Colour == Theme.Opp && Near(o.Rect.W, 36) && Near(o.Rect.H, 16)).ToList();
        Assert.Equal(tight.ClassCount, lit.Count);
        Assert.Contains(lit, o => Same(o.Rect, Layout.RangeCell(0, 0))); // AA
        Assert.Contains(texts, t => t.Text == "AA" && t.Style == Theme.RangeCellOn && t.Colour == Theme.Bg);
        Assert.Contains(texts, t => t.Text == "72o" && t.Style == Theme.RangeCell && t.Colour == Theme.Text3);
        Assert.Equal(169, texts.Count(t => t.Style == Theme.RangeCell || t.Style == Theme.RangeCellOn));

        // Side column: preset buttons and the bluff note with the share in amber.
        Assert.Contains(texts, t => t.Text == "Standard" && t.Style == Theme.Caption11);
        Assert.Contains(texts, t => t.Text == "25%" && t.Style == Theme.RangeNoteBold && t.Colour == Theme.Tie);
        Assert.Contains(texts, t => t.Text == "Bluffing " && t.Style == Theme.RangeNote);
    }

    [Fact]
    public void Hovered_range_cell_gets_a_1px_inset_ring()
    {
        var hand = PatsPokerPal.Engine.HandClass.FromGrid(2, 5);
        var ops = Build(MockStates.Deal('h') with { HoverRangeCell = hand.Index });
        var ring = Assert.Single(ops.OfType<OutlineOp>(), o => Same(o.Rect, Layout.RangeCell(2, 5)));
        Assert.Equal(1f, ring.Thickness);
        Assert.Equal(Theme.Text2, ring.Colour);
    }

    [Fact]
    public void Any_two_keeps_the_single_number_view()
    {
        var ops = Build(BuiltStates.Get('b'));
        var texts = ops.OfType<TextOp>().ToList();
        Assert.DoesNotContain(texts, t => t.Text == "vs any two cards");
        Assert.DoesNotContain(texts, t => t.Style == Theme.AltValue || t.Style == Theme.AltCaption);
        Assert.Contains(texts, t => t.Text == "Avg opp." && t.Style == Theme.TableHead);
        Assert.Contains(texts, t => t.Text == "equity" && t.Style == Theme.LegendLabel);
        Assert.Contains(texts, t => t.Text == "Monte Carlo");
        Assert.DoesNotContain(texts, t => t.Text.Contains('×'));

        // The strip: Any two lit, Edit, and the slider dimmed at 40%.
        Assert.Contains(texts, t => t.Text == "Edit");
        var bluff = Assert.Single(texts, t => t.Style == Theme.Bluff);
        Assert.Equal(0.40f, bluff.Colour.A, 3);
        Assert.Contains(ops.OfType<OutlineOp>(), o => o.Colour == Theme.Opp && Near(o.Rect.H, 30)); // the lit pill
    }

    [Fact]
    public void Custom_range_names_the_pill_custom()
    {
        var custom = MockStates.Deal('g') with
        {
            OpponentRange = PatsPokerPal.Engine.Range.Preset("Tight 10%").Toggle(PatsPokerPal.Engine.HandClass.Parse("AA")),
        };
        var texts = Build(custom).OfType<TextOp>().ToList();
        Assert.Contains(texts, t => t.Text == "Custom" && t.Style == Theme.Medium12);
        Assert.DoesNotContain(texts, t => t.Text == "Edit");
    }

    [Fact]
    public void State_g_draws_the_preflop_now_line_under_you()
    {
        var texts = Build(BuiltStates.Get('g')).OfType<TextOp>().ToList();
        var label = Assert.Single(texts, t => t.Text == "Now: " && t.Style == Theme.Made);
        var hand = Assert.Single(texts, t => t.Text == "Ace high (J kicker)" && t.Style == Theme.MadeBold);
        Assert.True(hand.X > label.X);
        Assert.Equal(label.Y, hand.Y);
    }

    [Fact]
    public void The_edit_pill_uses_the_small_triangle()
    {
        var texts = Build(BuiltStates.Get('b')).OfType<TextOp>().ToList();
        Assert.Contains(texts, t => t.Text == " ▸" && t.Style == Theme.Caption11);
        Assert.DoesNotContain(texts, t => t.Text == " ▶");
        // State b is running (its top-bar button reads "■ Stop"); the finished state c keeps the big "▶ Run" button.
        var finished = Build(BuiltStates.Get('c')).OfType<TextOp>().ToList();
        Assert.Contains(finished, t => t.Text == " ▸" && t.Style == Theme.Caption11);
        Assert.Contains(finished, t => t.Text == "▶ Run");
    }

    [Fact]
    public void Range_editor_draws_the_odds_feel_switch_and_its_caption()
    {
        var odds = Build(BuiltStates.Get('h')).OfType<TextOp>().ToList();
        var oddsSeg = Assert.Single(odds, t => t.Text == "Odds" && t.Style == Theme.Caption11);
        var feelSeg = Assert.Single(odds, t => t.Text == "Feel" && t.Style == Theme.Caption11);
        Assert.Equal(Theme.Text, oddsSeg.Colour); // active
        Assert.Equal(Theme.Text3, feelSeg.Colour);
        Assert.True(oddsSeg.X >= Layout.RangeSideX && feelSeg.X > oddsSeg.X);
        Assert.Contains(odds, t => t.Text == "strongest hands vs a random hand" && t.Style == Theme.RangeNote);
        Assert.DoesNotContain(odds, t => t.Text == "the hands real players play");

        var feel = Build(MockStates.Deal('h') with { PresetStyle = PresetStyle.Feel }).OfType<TextOp>().ToList();
        Assert.Contains(feel, t => t.Text == "the hands real players play" && t.Style == Theme.RangeNote);
        Assert.DoesNotContain(feel, t => t.Text == "strongest hands vs a random hand");
        Assert.Equal(Theme.Text, Assert.Single(feel, t => t.Text == "Feel" && t.Style == Theme.Caption11).Colour);
    }

    [Fact]
    public void The_lit_strip_pill_carries_the_feel_tag_only_for_feel_presets()
    {
        var feelTight = MockStates.Deal('g') with
        {
            PresetStyle = PresetStyle.Feel,
            OpponentRange = PatsPokerPal.Engine.Range.Preset("Tight 10%", PresetStyle.Feel),
        };
        var tags = Build(feelTight).OfType<TextOp>().Where(t => t.Text == " · feel").ToList();
        var tag = Assert.Single(tags);
        Assert.Equal(Theme.RangePresetPercent, tag.Style);
        Assert.Equal(Theme.Text3, tag.Colour);

        // The tag follows the lit pill's " 10%" tail.
        var tail = Assert.Single(Build(feelTight).OfType<TextOp>(), t => t.Text == " 10%" && t.Style == Theme.Medium12);
        Assert.True(tag.X > tail.X);

        static int FeelTags(ViewModel vm) => new SceneBuilder(RepoPaths.LoadedFonts).Build(vm).OfType<TextOp>().Count(t => t.Text == " · feel");
        Assert.Equal(0, FeelTags(MockStates.Deal('g'))); // Odds Tight
        Assert.Equal(0, FeelTags(feelTight with { OpponentRange = PatsPokerPal.Engine.Range.AnyTwo }));
        Assert.Equal(0, FeelTags(feelTight with { OpponentRange = feelTight.OpponentRange.Toggle(HandClass.Parse("AA")) }));
    }

    [Fact]
    public void Enumerating_footer_drops_the_total_when_it_would_overrun_its_cell()
    {
        // Heads-up (no orderings to divide by): 73,728 of 1,712,304 deals counted.
        var done = BuiltStates.Get('d');
        var vm = done with
        {
            RunState = RunState.Running,
            Odds = done.Odds! with { IsComplete = false, Hands = 73_728, DealCount = 1_712_304 },
        };
        Assert.True(vm.IsEnumerating);
        Assert.Equal("73,728 / 1,712,304", vm.FooterHandsValue);
        Assert.True(TextLayout.MeasureWidest(RepoPaths.LoadedFonts, Theme.FooterValue, vm.FooterHandsValue) > Layout.FooterColumnWidth);

        var texts = Build(vm).OfType<TextOp>().ToList();
        var hands = Assert.Single(texts, t => t.Style == Theme.FooterValue && Near(t.X, Layout.FooterColumnX(0)));
        Assert.Equal("73,728", hands.Text);
        Assert.True(TextLayout.Measure(RepoPaths.LoadedFonts, Theme.FooterValue, hands.Text) <= Layout.FooterColumnWidth);
        Assert.True(TextLayout.MeasureWidest(RepoPaths.LoadedFonts, Theme.FooterValue, hands.Text) <= Layout.FooterColumnWidth);
        Assert.Contains(texts, t => t.Text == "Elapsed");
    }

    [Fact]
    public void Footer_cell_width_matches_the_column_spacing()
    {
        Assert.Equal(436f / 3f, Layout.FooterColumnWidth, 3);
        Assert.Equal(Layout.FooterColumnWidth + Layout.FooterGap, Layout.FooterColumnX(1) - Layout.FooterColumnX(0), 3);
    }

    // =====================================================================================================
    // clear buttons (clear-mock shape.md)
    // =====================================================================================================

    private static readonly RectF[] ClearRects =
        [new(480, 298, 84, 36), new(568, 298, 84, 36), new(656, 298, 84, 36)];

    private static readonly string[] ClearLabels = ["Card", "Board", "All"];

    private static readonly string[] ClearHints = ["Bksp", "Ctrl Bksp", "Shift Bksp"];

    private static bool Inside(RectF outer, RectF inner) =>
        inner.X >= outer.X && inner.Y >= outer.Y && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;

    [Fact]
    public void Clear_label_buttons_and_hints_replace_the_ghost_buttons()
    {
        var ops = Build(BuiltStates.Get('b'));
        var texts = ops.OfType<TextOp>().ToList();

        var caps = Assert.Single(texts, t => t.Text == "Clear");
        Assert.Equal(Theme.Caps, caps.Style);
        Assert.Equal(480f, caps.X);
        Assert.Equal(274f, caps.Y);
        Assert.Equal(Theme.Text3, caps.Colour);

        for (int i = 0; i < 3; i++)
        {
            var r = ClearRects[i];
            var label = Assert.Single(texts, t => t.Text == ClearLabels[i] && t.Style == Theme.Button13);
            Assert.True(label.X > r.X && label.X < r.Right, $"{ClearLabels[i]} label is outside its button");
            Assert.Equal(r.CentreY - 10, label.Y);

            var hint = Assert.Single(texts, t => t.Text == ClearHints[i] && t.Style == Theme.Kbd);
            Assert.Equal(Align.Centre, hint.Align);
            Assert.Equal(r.CentreX, hint.X);
            Assert.Equal(338f, hint.Y);

            // The pictogram is drawn shapes only: Text2 outlines inside the button, and no other text op there.
            int outlines = ops.OfType<OutlineOp>().Count(o => Inside(r.Inflate(-1), o.Rect) && o.Colour.WithAlpha(1) == Theme.Text2.WithAlpha(1));
            Assert.Equal(i switch { 0 => 1, 1 => 3, _ => 5 }, outlines);
            Assert.Equal(label, Assert.Single(texts, t => t.Y >= r.Y && t.Y < r.Bottom && t.X >= r.X && t.X < r.Right));
        }

        foreach (string s in ClearLabels.Concat(ClearHints).Append("Clear"))
        {
            Assert.All(s, ch => Assert.InRange(ch, ' ', '~'));
        }

        Assert.DoesNotContain(texts, t => t.Text is "Clear card" or "Clear all");
    }

    [Fact]
    public void Clear_buttons_use_default_chrome_with_hover_and_held_looks()
    {
        var c = MockStates.Deal('c'); // all three enabled
        var rest = Build(c);
        foreach (var r in ClearRects)
        {
            Assert.Contains(rest.OfType<RoundedRectOp>(), o => Same(o.Rect, r.Inflate(-1)) && o.Colour == Theme.Surface2 && Near(o.Radius, 7));
            Assert.Contains(rest.OfType<OutlineOp>(), o => Same(o.Rect, r) && o.Colour == Theme.BorderStrong && Near(o.Radius, 8) && Near(o.Thickness, 1));
        }

        var hover = Build(c with { HoverClear = ClearButton.Board });
        Assert.Contains(hover.OfType<RoundedRectOp>(), o => Same(o.Rect, ClearRects[1].Inflate(-1)) && o.Colour == Theme.Surface3);
        Assert.Contains(hover.OfType<RoundedRectOp>(), o => Same(o.Rect, ClearRects[0].Inflate(-1)) && o.Colour == Theme.Surface2);

        // Held over: Surface fill under a 1 px Bg line, the label 1 px lower.
        var held = Build(c with { HoverClear = ClearButton.Card, PressedClear = ClearButton.Card });
        var inner = ClearRects[0].Inflate(-1);
        Assert.Contains(held.OfType<RoundedRectOp>(), o => Same(o.Rect, inner) && o.Colour == Theme.Bg);
        Assert.Contains(held.OfType<RoundedRectOp>(), o => Same(o.Rect, new RectF(inner.X, inner.Y + 1, inner.W, inner.H - 1)) && o.Colour == Theme.Surface);
        Assert.Equal(ClearRects[0].CentreY - 9, Assert.Single(held.OfType<TextOp>(), t => t.Text == "Card").Y);

        // Held but the pointer moved off: the rest look.
        var off = Build(c with { PressedClear = ClearButton.Card });
        Assert.Contains(off.OfType<RoundedRectOp>(), o => Same(o.Rect, inner) && o.Colour == Theme.Surface2);
    }

    [Fact]
    public void Disabled_clear_buttons_and_hints_draw_at_40_percent_with_no_hover_look()
    {
        var a = MockStates.Deal('a'); // no card: all three disabled
        var ops = Build(a with { HoverClear = ClearButton.All, PressedClear = ClearButton.All });
        for (int i = 0; i < 3; i++)
        {
            var fill = Assert.Single(ops.OfType<RoundedRectOp>(), o => Same(o.Rect, ClearRects[i].Inflate(-1)));
            Assert.Equal(Theme.Surface2.WithAlpha(0), fill.Colour.WithAlpha(0));
            Assert.Equal(0.40f, fill.Colour.A, 4);
            Assert.Equal(0.40f, Assert.Single(ops.OfType<TextOp>(), t => t.Text == ClearHints[i]).Colour.A, 4);
            Assert.Equal(0.40f, Assert.Single(ops.OfType<TextOp>(), t => t.Text == ClearLabels[i]).Colour.A, 4);
        }

        // State b: Board alone is disabled.
        var b = Build(MockStates.Deal('b'));
        Assert.Equal(1f, Assert.Single(b.OfType<TextOp>(), t => t.Text == "Card").Colour.A, 4);
        Assert.Equal(0.40f, Assert.Single(b.OfType<TextOp>(), t => t.Text == "Ctrl Bksp").Colour.A, 4);
    }

    [Fact]
    public void Hovering_an_enabled_clear_button_dims_exactly_the_cards_it_would_clear()
    {
        var c = MockStates.Deal('c'); // You Kh 9c, full board, nothing selected
        float SlotAlpha(IReadOnlyList<DrawOp> ops, int slot) =>
            Assert.Single(ops.OfType<SpriteOp>(), s => s.Key == CardAtlas.Slot(c.Slots[slot]!.Value)).Tint.A;
        float DropAlpha(IReadOnlyList<DrawOp> ops, int slot) =>
            Assert.Single(ops.OfType<RoundedRectOp>(), o => Same(o.Rect, Layout.Slots[slot].Offset(0, 2))).Colour.A;

        var board = Build(c with { HoverClear = ClearButton.Board });
        var restOps = Build(c);
        for (int i = ViewModel.Flop1; i <= ViewModel.River; i++)
        {
            Assert.Equal(0.35f, SlotAlpha(board, i), 4);
            Assert.Equal(DropAlpha(restOps, i) * 0.35f, DropAlpha(board, i), 4);
        }

        Assert.Equal(1f, SlotAlpha(board, ViewModel.You1), 4);
        Assert.Equal(1f, SlotAlpha(board, ViewModel.You2), 4);

        var card = Build(c with { HoverClear = ClearButton.Card });
        Assert.Equal(0.35f, SlotAlpha(card, ViewModel.River), 4);
        Assert.Equal(1f, SlotAlpha(card, ViewModel.Turn), 4);

        var all = Build(c with { HoverClear = ClearButton.All });
        foreach (int i in new[] { 0, 1, 4, 5, 6, 7, 8 })
        {
            Assert.Equal(0.35f, SlotAlpha(all, i), 4);
        }

        // The empty off known slots and the deck don't change.
        Assert.Equal(
            restOps.OfType<SpriteOp>().Where(s => !s.Key.StartsWith("slot/", StringComparison.Ordinal)),
            all.OfType<SpriteOp>().Where(s => !s.Key.StartsWith("slot/", StringComparison.Ordinal)));

        // A disabled button (Board in state b) dims nothing.
        var b = MockStates.Deal('b');
        var bBoard = Build(b with { HoverClear = ClearButton.Board });
        Assert.Equal(1f, Assert.Single(bBoard.OfType<SpriteOp>(), s => s.Key == CardAtlas.Slot(Card.Parse("As"))).Tint.A, 4);
    }

    [Fact]
    public void Exact_complete_run_shows_the_finished_look()
    {
        var texts = Build(BuiltStates.Get('d')).OfType<TextOp>().ToList();

        var headlines = texts.Where(t => t.Style == Theme.Headline).ToList();
        Assert.Equal(2, headlines.Count);
        Assert.All(headlines, t => Assert.Equal(Theme.Text, t.Colour));
        Assert.Contains(texts, t => t.Style == Theme.Margin && t.Text == "±0");
        Assert.Contains(texts, t => t.Text == "Finished in");
        Assert.DoesNotContain(texts, t => t.Text == "Elapsed");
        Assert.Contains(texts, t => t.Text == "Exact · finished");
        Assert.DoesNotContain(texts, t => t.Text.Contains(" / ", StringComparison.Ordinal));
        Assert.All(texts.Where(t => t.Style == Theme.Legend), t => Assert.Equal(Theme.Text2, t.Colour));
    }
}
