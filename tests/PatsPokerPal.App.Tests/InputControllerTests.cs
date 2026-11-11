using PatsPokerPal.App.Ui;
using PatsPokerPal.Engine;
using Range = PatsPokerPal.Engine.Range;

namespace PatsPokerPal.App.Tests;

/// <summary>The pure input rules (docs/ui-mock/index.html pick/act/keydown and the ticket's decided behaviour).</summary>
public class InputControllerTests
{
    private const double Now = 10.0;

    private static Card C(string code) => Card.Parse(code);

    private static ViewModel Vm(string you = "", string known = "", string board = "", bool knownOn = false,
        bool partner = false, int opponents = 1, int selected = -1, RunState run = RunState.Running)
    {
        var slots = new Card?[ViewModel.SlotCount];
        Fill(slots, ViewModel.You1, you);
        Fill(slots, ViewModel.Known1, known);
        Fill(slots, ViewModel.Flop1, board);
        return new ViewModel
        {
            Slots = slots,
            KnownOn = knownOn,
            WithPartner = partner,
            Opponents = opponents,
            SelectedSlot = selected,
            RunState = run,
        };
    }

    /// <summary>Fills slots from a start index; "-" leaves a slot empty (e.g. "2c 3c 4c - 6c").</summary>
    private static void Fill(Card?[] slots, int start, string cards)
    {
        var parts = cards.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            slots[start + i] = parts[i] == "-" ? null : Card.Parse(parts[i]);
        }
    }

    private static ViewModel Deck(ViewModel vm, string code) =>
        InputController.Click(vm, new HitTarget(HitKind.DeckCard, C(code).Index), Now);

    private static ViewModel Click(ViewModel vm, HitKind kind, int index = 0) =>
        InputController.Click(vm, new HitTarget(kind, index), Now);

    private static ViewModel Key(ViewModel vm, InputKey key) => InputController.Key(vm, key, Now);

    private static void AssertSameSlots(ViewModel expected, ViewModel actual)
    {
        for (int i = 0; i < ViewModel.SlotCount; i++)
        {
            Assert.Equal(expected.Slots[i], actual.Slots[i]);
        }
    }

    // =====================================================================================================
    // placement, selection and clearing
    // =====================================================================================================

    [Fact]
    public void Picks_advance_You1_You2_Flop1_with_the_known_hand_off()
    {
        var vm = MockStates.Deal('a'); // You 1 selected, known hand off
        vm = Deck(vm, "As");
        Assert.Equal(C("As"), vm.Slots[ViewModel.You1]);
        Assert.Equal(ViewModel.You2, vm.SelectedSlot);
        vm = Deck(vm, "Kd");
        Assert.Equal(C("Kd"), vm.Slots[ViewModel.You2]);
        Assert.Equal(ViewModel.Flop1, vm.SelectedSlot);
        vm = Deck(vm, "2c");
        Assert.Equal(ViewModel.Flop2, vm.SelectedSlot);
    }

    [Fact]
    public void Picks_advance_You2_to_Known1_with_the_known_hand_on()
    {
        var vm = Vm(you: "As", knownOn: true, selected: ViewModel.You2);
        vm = Deck(vm, "Kd");
        Assert.Equal(C("Kd"), vm.Slots[ViewModel.You2]);
        Assert.Equal(ViewModel.Known1, vm.SelectedSlot);
        vm = Deck(vm, "Qc");
        Assert.Equal(ViewModel.Known2, vm.SelectedSlot);
        vm = Deck(vm, "Qs");
        Assert.Equal(ViewModel.Flop1, vm.SelectedSlot);
    }

    [Fact]
    public void Selection_wraps_to_the_first_empty_slot_and_skips_the_off_known_slots()
    {
        // Known hand off: Known 1/2 are empty but not in the order. Only You 1 and the River are empty.
        var vm = Vm(you: "- Ah", board: "2c 3c 4c 5c", selected: ViewModel.River);
        vm = Deck(vm, "6c");
        Assert.Equal(C("6c"), vm.Slots[ViewModel.River]);
        Assert.Equal(ViewModel.You1, vm.SelectedSlot);
    }

    [Fact]
    public void With_every_slot_full_the_selection_stays_put()
    {
        var vm = Vm(you: "As", board: "2c 3c 4c 5c 6c", selected: ViewModel.You2);
        vm = Deck(vm, "Kd");
        Assert.Equal(ViewModel.You2, vm.SelectedSlot);
    }

    [Fact]
    public void With_nothing_selected_a_pick_fills_the_first_empty_slot()
    {
        var vm = Vm(you: "As", selected: -1);
        Assert.Equal(ViewModel.You2, InputController.NextEmpty(vm, -1));
        vm = Deck(vm, "Kd");
        Assert.Equal(C("Kd"), vm.Slots[ViewModel.You2]);
        Assert.Equal(ViewModel.Flop1, vm.SelectedSlot);
    }

    [Fact]
    public void Clicking_a_used_deck_card_selects_the_slot_holding_it()
    {
        var vm = Vm(you: "As Kd", board: "2c 3c 4c", selected: ViewModel.Turn);
        var after = Deck(vm, "3c");
        Assert.Equal(ViewModel.Flop2, after.SelectedSlot);
        AssertSameSlots(vm, after);
    }

    [Fact]
    public void Placing_into_a_filled_slot_releases_the_old_card()
    {
        var vm = Vm(you: "As Kd", selected: ViewModel.You1);
        vm = Deck(vm, "Qh");
        Assert.Equal(C("Qh"), vm.Slots[ViewModel.You1]);
        Assert.Equal(CardOwner.None, vm.OwnerOf(C("As")));
        Assert.Equal(CardOwner.You, vm.OwnerOf(C("Qh")));
        Assert.Equal(ViewModel.Flop1, vm.SelectedSlot); // next empty after You 1 (You 2 is full)
    }

    [Fact]
    public void Clicking_a_slot_selects_it_and_its_clear_button_empties_it()
    {
        var vm = Vm(you: "As Kd", selected: ViewModel.Flop1);
        Assert.Equal(ViewModel.You2, Click(vm, HitKind.Slot, ViewModel.You2).SelectedSlot);

        var cleared = Click(vm, HitKind.SlotClear, ViewModel.You1);
        Assert.Null(cleared.Slots[ViewModel.You1]);
        Assert.Equal(C("Kd"), cleared.Slots[ViewModel.You2]);
        Assert.Equal(ViewModel.You1, cleared.SelectedSlot);
    }

    [Fact]
    public void Clear_card_empties_the_selected_slot_by_button_and_by_Bksp()
    {
        var vm = Vm(you: "As Kd", board: "2c 3c 4c", selected: ViewModel.Flop2);
        foreach (var after in new[] { Click(vm, HitKind.ClearCard), Key(vm, InputKey.Backspace) })
        {
            Assert.Null(after.Slots[ViewModel.Flop2]);
            Assert.Equal(C("2c"), after.Slots[ViewModel.Flop1]);
            Assert.Equal(ViewModel.Flop2, after.SelectedSlot);
        }

        // Nothing selected: nothing changes.
        var none = Vm(you: "As Kd", selected: -1);
        AssertSameSlots(none, Click(none, HitKind.ClearCard));
    }

    [Fact]
    public void Clear_all_empties_every_slot_and_selects_You1_by_button_and_by_Shift_Bksp()
    {
        var vm = Vm(you: "As Kd", known: "Qc Qs", board: "2c 3c 4c 5c 6c", knownOn: true, selected: ViewModel.River);
        foreach (var after in new[] { Click(vm, HitKind.ClearAll), Key(vm, InputKey.ShiftBackspace) })
        {
            Assert.All(after.Slots, s => Assert.Null(s));
            Assert.Equal(ViewModel.You1, after.SelectedSlot);
            Assert.True(after.KnownOn);
        }
    }

    [Fact]
    public void Arrow_keys_move_through_the_order_and_wrap()
    {
        var off = Vm(selected: ViewModel.You2);
        Assert.Equal(ViewModel.Flop1, Key(off, InputKey.Right).SelectedSlot);
        Assert.Equal(ViewModel.You1, Key(off, InputKey.Left).SelectedSlot);
        Assert.Equal(ViewModel.You2, Key(Vm(selected: ViewModel.Flop1), InputKey.Left).SelectedSlot);
        Assert.Equal(ViewModel.You1, Key(Vm(selected: ViewModel.River), InputKey.Right).SelectedSlot);
        Assert.Equal(ViewModel.River, Key(Vm(selected: ViewModel.You1), InputKey.Left).SelectedSlot);

        var on = Vm(knownOn: true, selected: ViewModel.You2);
        Assert.Equal(ViewModel.Known1, Key(on, InputKey.Right).SelectedSlot);
        Assert.Equal(ViewModel.Known2, Key(Vm(knownOn: true, selected: ViewModel.Flop1), InputKey.Left).SelectedSlot);

        // From no selection: → goes to the first slot, ← to the last.
        Assert.Equal(ViewModel.You1, Key(Vm(selected: -1), InputKey.Right).SelectedSlot);
        Assert.Equal(ViewModel.River, Key(Vm(selected: -1), InputKey.Left).SelectedSlot);
    }

    [Fact]
    public void Hover_tracks_slots_and_deck_cards_and_keeps_the_instance_when_unchanged()
    {
        var vm = Vm();
        var overCard = InputController.Hover(vm, new HitTarget(HitKind.DeckCard, C("Qh").Index));
        Assert.Equal(C("Qh"), overCard.HoverDeckCard);
        Assert.Equal(-1, overCard.HoverSlot);
        Assert.Same(overCard, InputController.Hover(overCard, new HitTarget(HitKind.DeckCard, C("Qh").Index)));

        var overSlot = InputController.Hover(overCard, new HitTarget(HitKind.SlotClear, ViewModel.Turn));
        Assert.Equal(ViewModel.Turn, overSlot.HoverSlot);
        Assert.Null(overSlot.HoverDeckCard);

        var away = InputController.Hover(overSlot, HitTarget.None);
        Assert.Equal(-1, away.HoverSlot);
        Assert.Null(away.HoverDeckCard);
    }

    // =====================================================================================================
    // typed entry
    // =====================================================================================================

    [Theory]
    [InlineData("As", 14, Suit.Spades)]
    [InlineData("Kd", 13, Suit.Diamonds)]
    [InlineData("10h", 10, Suit.Hearts)]
    [InlineData("Th", 10, Suit.Hearts)]
    [InlineData("qc", 12, Suit.Clubs)]
    [InlineData("A♠", 14, Suit.Spades)]
    [InlineData("7♥", 7, Suit.Hearts)]
    [InlineData("j♦", 11, Suit.Diamonds)]
    [InlineData("10♣", 10, Suit.Clubs)]
    [InlineData("2S", 2, Suit.Spades)]
    public void Typed_cards_are_placed_in_the_selected_slot(string typed, int rank, Suit suit)
    {
        var vm = Vm(you: "5d", selected: ViewModel.You2);
        var after = InputController.Type(vm, typed, Now);
        Assert.Equal(new Card(rank, suit), after.Slots[ViewModel.You2]);
        Assert.Equal(ViewModel.Flop1, after.SelectedSlot);
        Assert.Equal("", after.TypedBuffer);
        Assert.Null(after.EntryError);
        Assert.True(after.EntrySeparatorPending);
    }

    [Fact]
    public void A_rank_waits_for_its_suit_and_10_waits_after_the_1()
    {
        var vm = Vm(selected: ViewModel.You1);
        var one = InputController.Type(vm, '1', Now);
        Assert.Equal("1", one.TypedBuffer);
        Assert.Null(one.Slots[ViewModel.You1]);
        var ten = InputController.Type(one, '0', Now);
        Assert.Equal("10", ten.TypedBuffer);
        var king = InputController.Type(vm, 'k', Now);
        Assert.Equal("K", king.TypedBuffer);
        Assert.Null(king.EntryError);

        // Bksp edits the buffer before it clears a slot.
        Assert.Equal("1", Key(ten, InputKey.Backspace).TypedBuffer);
    }

    [Fact]
    public void As_Kd_places_two_cards_and_the_space_is_a_separator_not_run_stop()
    {
        var vm = Vm(selected: ViewModel.You1, run: RunState.Running);
        var typed = InputController.Type(vm, "As Kd", Now);
        Assert.Equal(C("As"), typed.Slots[ViewModel.You1]);
        Assert.Equal(C("Kd"), typed.Slots[ViewModel.You2]);
        Assert.Equal(RunState.Running, typed.RunState);

        // Typed as keys: the Space key straight after a typed card is the separator.
        var a = InputController.Type(vm, "As", Now);
        var space = Key(a, InputKey.Space);
        Assert.Equal(RunState.Running, space.RunState);
        Assert.False(space.EntrySeparatorPending);
        var b = InputController.Type(space, "Kd", Now);
        Assert.Equal(C("As"), b.Slots[ViewModel.You1]);
        Assert.Equal(C("Kd"), b.Slots[ViewModel.You2]);
        Assert.Equal(RunState.Running, b.RunState);

        // The trailing Space after "Kd" is consumed too; the next one stops the run.
        var sep = Key(b, InputKey.Space);
        Assert.Equal(RunState.Running, sep.RunState);
        Assert.Equal(RunState.Paused, Key(sep, InputKey.Space).RunState);
    }

    [Theory]
    [InlineData("As", "A♠ is already in use")]
    [InlineData("a♠", "A♠ is already in use")]
    [InlineData("10h", "10♥ is already in use")]
    [InlineData("Th", "10♥ is already in use")]
    [InlineData("Kd", "K♦ is already in use")]
    public void A_card_already_in_a_slot_is_rejected_with_no_slot_change(string typed, string message)
    {
        var vm = Vm(you: "As Th", board: "Kd 7h 2c", selected: ViewModel.Turn);
        var after = InputController.Type(vm, typed, Now);
        Assert.Equal(message, after.EntryError);
        Assert.Equal(Now + InputController.ErrorFlashSeconds, after.EntryErrorUntil, 9);
        Assert.Equal("", after.TypedBuffer);
        Assert.Equal(ViewModel.Turn, after.SelectedSlot);
        Assert.False(after.EntrySeparatorPending);
        AssertSameSlots(vm, after);
    }

    [Theory]
    [InlineData("zz")]
    [InlineData("1x")]
    [InlineData("Ax")]
    [InlineData("100")]
    [InlineData("s")]
    public void Invalid_sequences_are_rejected_and_clear_the_buffer(string typed)
    {
        var vm = Vm(you: "As", selected: ViewModel.You2);
        var after = InputController.Type(vm, typed, Now);
        Assert.NotNull(after.EntryError);
        Assert.StartsWith("Not a card", after.EntryError);
        Assert.Equal("", after.TypedBuffer);
        Assert.Equal(ViewModel.You2, after.SelectedSlot);
        AssertSameSlots(vm, after);
    }

    [Fact]
    public void Tick_clears_the_entry_error_once_the_flash_time_is_up()
    {
        Assert.Equal(1.2, InputController.ErrorFlashSeconds);
        var vm = InputController.Type(Vm(selected: ViewModel.You1), "zz", 5.0);
        Assert.NotNull(vm.EntryError);
        Assert.Equal(6.2, vm.EntryErrorUntil, 9);

        var early = InputController.Tick(vm, 6.1);
        Assert.Same(vm, early);
        Assert.NotNull(early.EntryError);

        var done = InputController.Tick(vm, 6.2);
        Assert.Null(done.EntryError);
        Assert.Null(InputController.Tick(vm, 7.0).EntryError);
    }

    [Fact]
    public void A_click_clears_the_entry_error()
    {
        var vm = InputController.Type(Vm(selected: ViewModel.You1), "zz", Now);
        Assert.Null(Click(vm, HitKind.Slot, ViewModel.Flop1).EntryError);
    }

    // =====================================================================================================
    // toggles, partner rule and opponents
    // =====================================================================================================

    [Fact]
    public void Switching_the_known_hand_on_clears_its_slots_selects_Known1_and_starts_against_you()
    {
        // Leftover known cards and a partner flag (as a stale state would have) are cleared.
        var vm = Vm(you: "As Kd", known: "Qc Qs", knownOn: false, partner: true, opponents: 2, selected: ViewModel.Flop1);
        foreach (var kind in new[] { HitKind.KnownSwitch, HitKind.AddKnown })
        {
            var on = Click(vm, kind);
            Assert.True(on.KnownOn);
            Assert.Null(on.Slots[ViewModel.Known1]);
            Assert.Null(on.Slots[ViewModel.Known2]);
            Assert.False(on.WithPartner);
            Assert.Equal(ViewModel.Known1, on.SelectedSlot);
            Assert.Equal(C("As"), on.Slots[ViewModel.You1]);
        }
    }

    [Fact]
    public void Switching_the_known_hand_off_clears_its_slots_and_resets_partner_mode()
    {
        var vm = Vm(you: "As Kd", known: "Qc Qs", knownOn: true, partner: true, opponents: 2, selected: ViewModel.Known2);
        var off = Click(vm, HitKind.KnownSwitch);
        Assert.False(off.KnownOn);
        Assert.Null(off.Slots[ViewModel.Known1]);
        Assert.Null(off.Slots[ViewModel.Known2]);
        Assert.False(off.WithPartner);
        Assert.Equal(ViewModel.Flop1, off.SelectedSlot); // first empty slot in the known-off order
        Assert.Equal(CardOwner.None, off.OwnerOf(C("Qc")));
    }

    [Fact]
    public void With_you_needs_at_least_one_opponent_and_against_you_turns_partner_off()
    {
        var vm = Vm(you: "As Kd", known: "Qc Qs", knownOn: true, opponents: 0);
        var with = Click(vm, HitKind.With);
        Assert.True(with.WithPartner);
        Assert.Equal(1, with.Opponents);

        var keep = Click(vm with { Opponents = 4 }, HitKind.With);
        Assert.Equal(4, keep.Opponents);

        var against = Click(with, HitKind.Against);
        Assert.False(against.WithPartner);
        Assert.Equal(1, against.Opponents);
    }

    [Fact]
    public void Opponents_stay_within_0_to_9_by_keys_stepper_and_pips()
    {
        var nine = Vm(opponents: 9);
        Assert.Equal(9, Key(nine, InputKey.Plus).Opponents);
        Assert.Equal(9, Click(nine, HitKind.OpponentPlus).Opponents);
        Assert.Equal(8, Key(nine, InputKey.Minus).Opponents);

        var zero = Vm(opponents: 0);
        Assert.Equal(0, Key(zero, InputKey.Minus).Opponents);
        Assert.Equal(0, Click(zero, HitKind.OpponentMinus).Opponents);
        Assert.Equal(1, Key(zero, InputKey.Plus).Opponents);
        Assert.Equal(1, Click(zero, HitKind.OpponentPlus).Opponents);

        var three = Vm(opponents: 3);
        Assert.Equal(9, Click(three, HitKind.Pip, 9).Opponents);
        Assert.Equal(1, Click(three, HitKind.Pip, 1).Opponents);
        Assert.Equal(0, Click(three, HitKind.Pip, 3).Opponents); // the lit top pip again gives 0
        Assert.Equal(0, Click(nine, HitKind.Pip, 9).Opponents);

        var count = 0;
        var vm = zero;
        for (int i = 0; i < 15; i++)
        {
            vm = Key(vm, InputKey.Plus);
            count = vm.Opponents;
            Assert.InRange(count, 0, 9);
        }

        Assert.Equal(9, count);
    }

    [Fact]
    public void The_stepper_and_plus_minus_are_ignored_in_heads_up()
    {
        var headsUp = Vm(you: "As Kd", known: "Qc Qs", knownOn: true, partner: false, opponents: 3);
        Assert.True(headsUp.HeadsUp);
        Assert.Equal(3, Key(headsUp, InputKey.Plus).Opponents);
        Assert.Equal(3, Key(headsUp, InputKey.Minus).Opponents);
        Assert.Equal(3, Click(headsUp, HitKind.OpponentPlus).Opponents);
        Assert.Equal(3, Click(headsUp, HitKind.OpponentMinus).Opponents);
        Assert.Equal(3, Click(headsUp, HitKind.Pip, 5).Opponents);
    }

    [Fact]
    public void Space_and_the_button_toggle_running_and_paused_only()
    {
        Assert.Equal(RunState.Paused, Key(Vm(run: RunState.Running), InputKey.Space).RunState);
        Assert.Equal(RunState.Running, Key(Vm(run: RunState.Paused), InputKey.Space).RunState);
        Assert.Equal(RunState.Blocked, Key(Vm(run: RunState.Blocked), InputKey.Space).RunState);
        Assert.Equal(RunState.ExactFinished, Key(Vm(run: RunState.ExactFinished), InputKey.Space).RunState);

        Assert.Equal(RunState.Paused, Click(Vm(run: RunState.Running), HitKind.RunStop).RunState);
        Assert.Equal(RunState.Running, Click(Vm(run: RunState.Paused), HitKind.RunStop).RunState);
        Assert.Equal(RunState.Blocked, Click(Vm(run: RunState.Blocked), HitKind.RunStop).RunState);
        Assert.Equal(RunState.ExactFinished, Click(Vm(run: RunState.ExactFinished), HitKind.RunStop).RunState);
    }

    // =====================================================================================================
    // opponent range strip and editor
    // =====================================================================================================

    private static readonly Range Tight = Range.Preset("Tight 10%");

    private static int Cell(string hand) => HandClass.Parse(hand).Index;

    private static ViewModel HeadsUpVm() => Vm(you: "As Kd", known: "Qc Qs", knownOn: true, partner: false, opponents: 3);

    [Fact]
    public void Preset_pills_set_the_range()
    {
        var vm = Vm(you: "Ah Jd");
        Assert.True(vm.OpponentRange.IsAnyTwo);
        Assert.Equal("Any two", vm.RangeLabel);

        var tight = Click(vm, HitKind.RangePreset, 3);
        Assert.Equal(Tight, tight.OpponentRange);
        Assert.Equal("Tight", tight.RangeLabel);
        Assert.False(tight.IsCustomRange);

        Assert.Equal(Range.Preset("Loose 40%"), Click(tight, HitKind.RangePreset, 1).OpponentRange);
        Assert.Equal("Standard", Click(tight, HitKind.RangePreset, 2).RangeLabel);
        Assert.True(Click(tight, HitKind.RangePreset, 0).OpponentRange.IsAnyTwo);

        // Out-of-range indices change nothing.
        Assert.Same(tight, Click(tight, HitKind.RangePreset, 4));
        Assert.Same(tight, Click(tight, HitKind.RangePreset, -1));
    }

    [Fact]
    public void Preset_pills_are_ignored_in_heads_up()
    {
        var headsUp = HeadsUpVm();
        Assert.True(headsUp.HeadsUp);
        Assert.True(Click(headsUp, HitKind.RangePreset, 3).OpponentRange.IsAnyTwo);
    }

    [Fact]
    public void The_style_switch_re_applies_the_selected_preset_in_the_new_style()
    {
        var tightOdds = Vm(you: "Ah Jd") with { OpponentRange = Tight };

        var feel = Click(tightOdds, HitKind.PresetStyle, 1);
        Assert.Equal(PresetStyle.Feel, feel.PresetStyle);
        Assert.Equal(Range.Preset("Tight 10%", PresetStyle.Feel), feel.OpponentRange);
        Assert.Equal(128, feel.OpponentRange.Combos);
        Assert.Equal("Tight", feel.RangeLabel);

        var back = Click(feel, HitKind.PresetStyle, 0);
        Assert.Equal(PresetStyle.Odds, back.PresetStyle);
        Assert.Same(Tight, back.OpponentRange);
        Assert.Equal("Tight", back.RangeLabel);
    }

    [Fact]
    public void The_style_switch_leaves_a_custom_range_alone()
    {
        var custom = Vm(you: "Ah Jd") with { OpponentRange = Tight.Toggle(HandClass.Parse("AA")) };
        Assert.True(custom.IsCustomRange);

        var feel = Click(custom, HitKind.PresetStyle, 1);
        Assert.Equal(PresetStyle.Feel, feel.PresetStyle);
        Assert.Same(custom.OpponentRange, feel.OpponentRange);
        Assert.Equal("Custom", feel.RangeLabel);
    }

    [Fact]
    public void The_style_switch_returns_the_same_instance_for_the_same_style_or_a_bad_index()
    {
        var vm = Vm(you: "Ah Jd") with { OpponentRange = Tight };
        Assert.Same(vm, Click(vm, HitKind.PresetStyle, 0));
        Assert.Same(vm, Click(vm, HitKind.PresetStyle, 2));
        Assert.Same(vm, Click(vm, HitKind.PresetStyle, -1));

        var feel = vm with { PresetStyle = PresetStyle.Feel };
        Assert.Same(feel, Click(feel, HitKind.PresetStyle, 1));
    }

    [Fact]
    public void Preset_pills_apply_the_preset_in_the_active_style()
    {
        var feel = Vm(you: "Ah Jd") with { PresetStyle = PresetStyle.Feel };
        Assert.Equal(Range.Preset("Loose 40%", PresetStyle.Feel), Click(feel, HitKind.RangePreset, 1).OpponentRange);
        Assert.Equal(518, Click(feel, HitKind.RangePreset, 1).OpponentRange.Combos);
        Assert.Equal("Tight", Click(feel, HitKind.RangePreset, 3).RangeLabel);
        Assert.Equal(Range.Preset("Loose 40%"), Click(Vm(you: "Ah Jd"), HitKind.RangePreset, 1).OpponentRange);
    }

    [Fact]
    public void A_cell_toggle_makes_the_range_custom_with_the_right_combo_count()
    {
        var vm = Vm(you: "Ah Jd") with { OpponentRange = Tight };
        Assert.Equal(134, vm.OpponentRange.Combos);

        // AA (6 combos) out of Tight: 128.
        var noAces = Click(vm, HitKind.RangeCell, Cell("AA"));
        Assert.Equal(128, noAces.OpponentRange.Combos);
        Assert.False(noAces.OpponentRange.Contains(HandClass.Parse("AA")));
        Assert.Equal("Custom", noAces.RangeLabel);
        Assert.True(noAces.IsCustomRange);

        // 72o (12 combos) into Tight: 146.
        var plus72 = Click(vm, HitKind.RangeCell, Cell("72o"));
        Assert.Equal(146, plus72.OpponentRange.Combos);
        Assert.Equal("Custom", plus72.RangeLabel);

        // Toggling AA back in gives Tight again.
        Assert.Equal("Tight", Click(noAces, HitKind.RangeCell, Cell("AA")).RangeLabel);

        // Out-of-range indices change nothing.
        Assert.Same(vm, Click(vm, HitKind.RangeCell, 169));
        Assert.Same(vm, Click(vm, HitKind.RangeCell, -1));
    }

    [Fact]
    public void Dragging_paints_the_way_the_first_cell_decided()
    {
        var vm = Vm(you: "Ah Jd") with { OpponentRange = Tight };

        // Click AA (in Tight): removes it and starts a remove-drag.
        var down = Click(vm, HitKind.RangeCell, Cell("AA"));
        Assert.Equal(PointerDrag.PaintRemove, down.Drag);
        Assert.False(down.OpponentRange.Contains(HandClass.Parse("AA")));

        // Over KK (in Tight): removed, never toggled back in.
        var kk = InputController.Drag(down, new HitTarget(HitKind.RangeCell, Cell("KK")));
        Assert.False(kk.OpponentRange.Contains(HandClass.Parse("KK")));
        Assert.Equal(122, kk.OpponentRange.Combos); // 134 − 6 (AA) − 6 (KK)

        // Back over AA (already out) and over 72o (not a member): stays out, same instance.
        Assert.Same(kk, InputController.Drag(kk, new HitTarget(HitKind.RangeCell, Cell("AA"))));
        var over72 = InputController.Drag(kk, new HitTarget(HitKind.RangeCell, Cell("72o")));
        Assert.Same(kk, over72);
        Assert.False(over72.OpponentRange.Contains(HandClass.Parse("72o")));

        // Something that isn't a cell changes nothing.
        Assert.Same(kk, InputController.Drag(kk, new HitTarget(HitKind.DeckCard, C("2c").Index)));

        // Release ends the drag; a drag after it changes nothing and keeps the instance.
        var up = InputController.Release(kk);
        Assert.Equal(PointerDrag.None, up.Drag);
        Assert.Same(up, InputController.Release(up));
        Assert.Same(up, InputController.Drag(up, new HitTarget(HitKind.RangeCell, Cell("QQ"))));

        // An add-drag from a non-member paints members in.
        var add = Click(vm, HitKind.RangeCell, Cell("72o"));
        Assert.Equal(PointerDrag.PaintAdd, add.Drag);
        var add2 = InputController.Drag(add, new HitTarget(HitKind.RangeCell, Cell("32o")));
        Assert.True(add2.OpponentRange.Contains(HandClass.Parse("32o")));
        Assert.Same(add2, InputController.Drag(add2, new HitTarget(HitKind.RangeCell, Cell("AA")))); // already in
        Assert.True(add2.OpponentRange.Contains(HandClass.Parse("72o")));
    }

    [Theory]
    [InlineData(37, 35)]
    [InlineData(38, 40)]
    [InlineData(0, 0)]
    [InlineData(100, 100)]
    [InlineData(2, 0)]
    [InlineData(3, 5)]
    [InlineData(-10, 0)]
    [InlineData(120, 100)]
    public void Bluff_slider_snaps_to_steps_of_5_within_0_to_100(int index, int expected)
    {
        Assert.Equal(expected, InputController.SnapBluff(index));
        var vm = Vm(you: "Ah Jd") with { OpponentRange = Tight, BluffPercent = 50 };
        var after = Click(vm, HitKind.BluffSlider, index);
        Assert.Equal(expected, after.BluffPercent);
        Assert.Equal(PointerDrag.Slider, after.Drag);
    }

    [Fact]
    public void Bluff_slider_drags_and_is_disabled_under_any_two_and_in_heads_up()
    {
        var vm = Vm(you: "Ah Jd") with { OpponentRange = Tight };
        var down = Click(vm, HitKind.BluffSlider, 50);
        var moved = InputController.Drag(down, new HitTarget(HitKind.BluffSlider, 70));
        Assert.Equal(70, moved.BluffPercent);
        Assert.Same(moved, InputController.Drag(moved, new HitTarget(HitKind.BluffSlider, 70)));
        Assert.Same(moved, InputController.Drag(moved, new HitTarget(HitKind.RangeCell, Cell("AA")))); // slider drag never paints

        // Any two: the slider is off.
        var anyTwo = Vm(you: "Ah Jd");
        Assert.Equal(25, anyTwo.BluffPercent);
        var anyClick = Click(anyTwo, HitKind.BluffSlider, 60);
        Assert.Equal(25, anyClick.BluffPercent);
        Assert.Equal(PointerDrag.None, anyClick.Drag);

        // Heads-up (known hand against you, no partner): off as well, whatever the range.
        var headsUp = HeadsUpVm() with { OpponentRange = Tight };
        Assert.Equal(25, Click(headsUp, HitKind.BluffSlider, 60).BluffPercent);
        Assert.Equal(25, InputController.Drag(headsUp with { Drag = PointerDrag.Slider }, new HitTarget(HitKind.BluffSlider, 60)).BluffPercent);
    }

    [Fact]
    public void Range_and_deck_tabs_switch_the_deck_panel()
    {
        var vm = Vm();
        Assert.False(vm.RangeTabOpen);
        var open = Click(vm, HitKind.RangeTab);
        Assert.True(open.RangeTabOpen);
        Assert.Same(open, InputController.Click(open, new HitTarget(HitKind.RangeTab), Now));
        Assert.False(Click(open, HitKind.DeckTab).RangeTabOpen);
        Assert.Same(vm, InputController.Click(vm, new HitTarget(HitKind.DeckTab), Now));
    }

    [Fact]
    public void Hover_tracks_range_cells_and_keeps_the_instance_when_unchanged()
    {
        var vm = Vm() with { RangeTabOpen = true };
        var over = InputController.Hover(vm, new HitTarget(HitKind.RangeCell, Cell("AKs")));
        Assert.Equal(Cell("AKs"), over.HoverRangeCell);
        Assert.Same(over, InputController.Hover(over, new HitTarget(HitKind.RangeCell, Cell("AKs"))));
        Assert.Equal(-1, InputController.Hover(over, HitTarget.None).HoverRangeCell);
        Assert.Equal(-1, InputController.Hover(over, new HitTarget(HitKind.DeckCard, C("Qh").Index)).HoverRangeCell);
    }
}
