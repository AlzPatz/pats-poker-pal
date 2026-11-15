using PatsPokerPal.Engine;
using Range = PatsPokerPal.Engine.Range;

namespace PatsPokerPal.App.Ui;

/// <summary>Keys the input rules act on (typed card characters go through <see cref="InputController.Type(ViewModel, char, double)"/>).</summary>
public enum InputKey
{
    Backspace,
    ShiftBackspace,
    CtrlBackspace,
    Left,
    Right,
    Space,
    Plus,
    Minus,
}

/// <summary>
/// The input rules as pure functions from the current <see cref="ViewModel"/> to the next, with no Yak2D types:
/// pointer hover and clicks on <see cref="HitTarget"/>s, keys, and typed cards. Ported from the mock's script
/// (docs/ui-mock/index.html: order/nextEmpty 310–315, pick 517–523, bind 524–546, act and keydown 547–569) and the
/// operator's decisions in the ticket. <c>now</c> is fixed-step time (ticks / 60), never wall time.
/// Deviations from the mock: with no selection the first pick goes to the first empty slot of the order (the mock
/// starts after You 1); turning the known hand on resets partner mode to Against you; + / − and the stepper are
/// ignored in heads-up, where the stepper is drawn disabled. The opponent-range strip and editor (index.html rangeBar
/// and rangeEditor) are here too: presets (built in the view model's <see cref="ViewModel.PresetStyle"/>), the
/// Odds | Feel switch (re-applies a selected preset in the new style, leaves a custom range alone), the
/// Deck | Opponent range tabs, grid cells painted by <see cref="Drag(ViewModel, HitTarget)"/> and the bluff slider in
/// steps of 5.
/// </summary>
public static class InputController
{
    /// <summary>How long a rejected typed card's red border and message show, in seconds.</summary>
    public const double ErrorFlashSeconds = 1.2;

    private static readonly int[] OrderKnownOn = [0, 1, 2, 3, 4, 5, 6, 7, 8];
    private static readonly int[] OrderKnownOff = [0, 1, 4, 5, 6, 7, 8];

    private const string SuitGlyphs = "♠♥♦♣";

    /// <summary>Slot order for selection: You 1, You 2, (Known 1, Known 2 if on), Flop 1–3, Turn, River.</summary>
    public static IReadOnlyList<int> Order(bool knownOn) => knownOn ? OrderKnownOn : OrderKnownOff;

    /// <summary>
    /// The next empty slot after <paramref name="from"/> in the order, wrapping (index.html nextEmpty); from −1, the
    /// first empty slot. With no empty slot, <paramref name="from"/>.
    /// </summary>
    public static int NextEmpty(ViewModel vm, int from)
    {
        var o = Order(vm.KnownOn);
        if (from < 0)
        {
            foreach (int i in o)
            {
                if (vm.Slots[i] is null)
                {
                    return i;
                }
            }

            return from;
        }

        int start = Math.Max(0, IndexOf(o, from));
        for (int k = 1; k <= o.Count; k++)
        {
            int i = o[(start + k) % o.Count];
            if (vm.Slots[i] is null)
            {
                return i;
            }
        }

        return from;
    }

    // =====================================================================================================
    // pointer
    // =====================================================================================================

    /// <summary>
    /// Hover state for the target under the pointer (returns the same instance when nothing changes). A clear button
    /// sets <see cref="ViewModel.HoverClear"/> only while it is enabled; a disabled one leaves it None.
    /// </summary>
    public static ViewModel Hover(ViewModel vm, HitTarget target)
    {
        int slot = target.Kind is HitKind.Slot or HitKind.SlotClear ? target.Index : -1;
        Card? card = target.Kind == HitKind.DeckCard ? Card.FromIndex(target.Index) : null;
        int cell = target.Kind == HitKind.RangeCell ? target.Index : -1;
        var clear = ClearButtonOf(target.Kind);
        if (!CanClear(vm, clear))
        {
            clear = ClearButton.None;
        }

        return vm.HoverSlot == slot && vm.HoverDeckCard == card && vm.HoverRangeCell == cell && vm.HoverClear == clear
            ? vm
            : vm with { HoverSlot = slot, HoverDeckCard = card, HoverRangeCell = cell, HoverClear = clear };
    }

    /// <summary>
    /// A left click on a target. Any click clears the entry error and the pending separator. A click on a disabled
    /// clear button does nothing more; an enabled one acts on press and sets <see cref="ViewModel.PressedClear"/>.
    /// </summary>
    public static ViewModel Click(ViewModel vm, HitTarget target, double now)
    {
        var v = vm.EntryError is null && !vm.EntrySeparatorPending ? vm : vm with { EntryError = null, EntrySeparatorPending = false };
        var clear = ClearButtonOf(target.Kind);
        if (clear != ClearButton.None)
        {
            if (!CanClear(v, clear))
            {
                return v;
            }

            var cleared = clear switch
            {
                ClearButton.Card => ClearCard(v),
                ClearButton.Board => ClearBoard(v),
                _ => ClearAll(v),
            };
            return cleared with { PressedClear = clear };
        }

        switch (target.Kind)
        {
            case HitKind.Slot:
                return IsSelectable(v, target.Index) ? v with { SelectedSlot = target.Index } : v;
            case HitKind.SlotClear:
                return IsSelectable(v, target.Index) ? v with { Slots = Set(v.Slots, target.Index, null), SelectedSlot = target.Index } : v;
            case HitKind.DeckCard:
                return target.Index is >= 0 and <= 51 ? Pick(v, Card.FromIndex(target.Index)) : v;
            case HitKind.KnownSwitch:
            case HitKind.AddKnown:
                return ToggleKnown(v);
            case HitKind.Against:
                return v.KnownOn ? v with { WithPartner = false } : v;
            case HitKind.With:
                return v.KnownOn ? v with { WithPartner = true, Opponents = Math.Max(v.Opponents, 1) } : v;
            case HitKind.OpponentMinus:
                return Step(v, -1);
            case HitKind.OpponentPlus:
                return Step(v, +1);
            case HitKind.Pip:
                return v.HeadsUp || target.Index is < 1 or > 9 ? v : v with { Opponents = target.Index == v.Opponents ? 0 : target.Index };
            case HitKind.RunStop:
                return RunStop(v);
            case HitKind.RangePreset:
                // The strip is off in heads-up: the known hand has fixed cards.
                return v.HeadsUp || target.Index < 0 || target.Index >= Range.PresetNames.Count
                    ? v
                    : v with { OpponentRange = Range.Preset(Range.PresetNames[target.Index], v.PresetStyle) };
            case HitKind.PresetStyle:
                return SetPresetStyle(v, target.Index);
            case HitKind.RangeTab:
                return v.RangeTabOpen ? v : v with { RangeTabOpen = true };
            case HitKind.DeckTab:
                return v.RangeTabOpen ? v with { RangeTabOpen = false } : v;
            case HitKind.RangeCell:
            {
                if (target.Index < 0 || target.Index >= HandClass.All.Length)
                {
                    return v;
                }

                // The first cell decides the drag: painting in if it was out, out if it was in.
                var hand = HandClass.All[target.Index];
                bool add = !v.OpponentRange.Contains(hand);
                return v with { OpponentRange = v.OpponentRange.Toggle(hand), Drag = add ? PointerDrag.PaintAdd : PointerDrag.PaintRemove };
            }

            case HitKind.BluffSlider:
                return BluffDisabled(v) ? v : v with { BluffPercent = SnapBluff(target.Index), Drag = PointerDrag.Slider };
            default:
                return v;
        }
    }

    /// <summary>
    /// The left button held over a target after a click: range cells are painted in or out as the first cell
    /// decided (With/Without, never Toggle), the slider follows its band. Anything else, or no change, returns the
    /// same instance (scene rebuilds key on instance identity).
    /// </summary>
    public static ViewModel Drag(ViewModel vm, HitTarget target)
    {
        switch (vm.Drag)
        {
            case PointerDrag.PaintAdd:
            case PointerDrag.PaintRemove:
            {
                if (target.Kind != HitKind.RangeCell || target.Index < 0 || target.Index >= HandClass.All.Length)
                {
                    return vm;
                }

                var hand = HandClass.All[target.Index];
                var next = vm.Drag == PointerDrag.PaintAdd ? vm.OpponentRange.With(hand) : vm.OpponentRange.Without(hand);
                return ReferenceEquals(next, vm.OpponentRange) ? vm : vm with { OpponentRange = next };
            }

            case PointerDrag.Slider:
            {
                if (target.Kind != HitKind.BluffSlider || BluffDisabled(vm))
                {
                    return vm;
                }

                int bluff = SnapBluff(target.Index);
                return bluff == vm.BluffPercent ? vm : vm with { BluffPercent = bluff };
            }

            default:
                return vm;
        }
    }

    /// <summary>The left button went up: the drag and the held clear button end (same instance when there was neither).</summary>
    public static ViewModel Release(ViewModel vm) => vm.Drag == PointerDrag.None && vm.PressedClear == ClearButton.None
        ? vm
        : vm with { Drag = PointerDrag.None, PressedClear = ClearButton.None };

    // =====================================================================================================
    // clear buttons
    // =====================================================================================================

    /// <summary>
    /// The slot Clear card (and Bksp) empties, backspace-style: from the selection (or the end of the order when
    /// nothing is selected) back through <see cref="Order"/> to the nearest filled slot, the selection itself first.
    /// No wrap; −1 when no slot at or before the selection holds a card.
    /// </summary>
    public static int ClearCardTarget(ViewModel vm)
    {
        var o = Order(vm.KnownOn);
        int start = vm.SelectedSlot < 0 ? o.Count - 1 : IndexOf(o, vm.SelectedSlot);
        for (int k = start; k >= 0; k--)
        {
            if (vm.Slots[o[k]] is not null)
            {
                return o[k];
            }
        }

        return -1;
    }

    /// <summary>
    /// Whether a clear button is enabled: Card while <see cref="ClearCardTarget"/> finds a card, Board while a board
    /// slot (Flop 1 to River) holds one, All while any slot does. None is never enabled.
    /// </summary>
    public static bool CanClear(ViewModel vm, ClearButton button) => button switch
    {
        ClearButton.Card => ClearCardTarget(vm) >= 0,
        ClearButton.Board => BoardSlots().Any(i => vm.Slots[i] is not null),
        ClearButton.All => vm.AnyCard,
        _ => false,
    };

    /// <summary>The filled slots a clear button would empty (the hover preview dims these); empty for None.</summary>
    public static IReadOnlyList<int> ClearedSlots(ViewModel vm, ClearButton button)
    {
        switch (button)
        {
            case ClearButton.Card:
            {
                int t = ClearCardTarget(vm);
                return t >= 0 ? [t] : [];
            }

            case ClearButton.Board:
                return BoardSlots().Where(i => vm.Slots[i] is not null).ToArray();
            case ClearButton.All:
                return Enumerable.Range(0, ViewModel.SlotCount).Where(i => vm.Slots[i] is not null).ToArray();
            default:
                return [];
        }
    }

    private static IEnumerable<int> BoardSlots() => Enumerable.Range(ViewModel.Flop1, ViewModel.River - ViewModel.Flop1 + 1);

    private static ClearButton ClearButtonOf(HitKind kind) => kind switch
    {
        HitKind.ClearCard => ClearButton.Card,
        HitKind.ClearBoard => ClearButton.Board,
        HitKind.ClearAll => ClearButton.All,
        _ => ClearButton.None,
    };

    /// <summary>A bluff share snapped to the slider's steps of 5, within 0..100 (the mock's Math.round(frac·20)·5).</summary>
    public static int SnapBluff(int value) =>
        Math.Clamp((int)Math.Round(value / (double)Layout.BluffStep, MidpointRounding.AwayFromZero) * Layout.BluffStep, 0, 100);

    /// <summary>The slider is disabled under Any two and in heads-up.</summary>
    private static bool BluffDisabled(ViewModel vm) => vm.HeadsUp || vm.OpponentRange.IsAnyTwo;

    /// <summary>
    /// Places a deck card (index.html pick): a used card selects the slot holding it; a free card goes into the
    /// selected slot (or the first empty one), releasing any card that was there, and the selection moves on to the
    /// next empty slot.
    /// </summary>
    public static ViewModel Pick(ViewModel vm, Card card)
    {
        int holder = SlotOf(vm, card);
        if (holder >= 0)
        {
            return vm with { SelectedSlot = holder };
        }

        int target = vm.SelectedSlot >= 0 ? vm.SelectedSlot : NextEmpty(vm, -1);
        if (target < 0 || !IsSelectable(vm, target))
        {
            return vm;
        }

        var placed = vm with { Slots = Set(vm.Slots, target, card) };
        return placed with { SelectedSlot = NextEmpty(placed, target) };
    }

    // =====================================================================================================
    // keys
    // =====================================================================================================

    /// <summary>
    /// A key press: Bksp (deletes a typed character, else Clear card), Ctrl+Bksp (Clear board), Shift+Bksp (Clear
    /// all), ← →, Space, + and −. Ctrl+Bksp and Shift+Bksp also empty the typed buffer and the pending separator;
    /// their slot change is skipped when the button would be disabled.
    /// </summary>
    public static ViewModel Key(ViewModel vm, InputKey key, double now)
    {
        switch (key)
        {
            case InputKey.Backspace:
                if (vm.TypedBuffer.Length > 0)
                {
                    return vm with { TypedBuffer = vm.TypedBuffer[..^1], EntrySeparatorPending = false };
                }

                return ClearCard(NoSeparator(vm));
            case InputKey.CtrlBackspace:
                return ClearBoard(NoSeparator(vm) with { TypedBuffer = "" });
            case InputKey.ShiftBackspace:
                return ClearAll(NoSeparator(vm) with { TypedBuffer = "" });
            case InputKey.Space:
                if (vm.EntrySeparatorPending || vm.TypedBuffer.Length > 0)
                {
                    return vm with { EntrySeparatorPending = false, TypedBuffer = "" };
                }

                return RunStop(vm);
            case InputKey.Plus:
                return Step(NoSeparator(vm), +1);
            case InputKey.Minus:
                return Step(NoSeparator(vm), -1);
            case InputKey.Left:
            case InputKey.Right:
            {
                var o = Order(vm.KnownOn);
                int k = IndexOf(o, vm.SelectedSlot);
                int next = k < 0
                    ? (key == InputKey.Right ? o[0] : o[o.Count - 1])
                    : o[(k + (key == InputKey.Right ? 1 : o.Count - 1)) % o.Count];
                return NoSeparator(vm) with { SelectedSlot = next };
            }

            default:
                return vm;
        }
    }

    // =====================================================================================================
    // typed cards
    // =====================================================================================================

    /// <summary>Types a string, one character at a time (e.g. "As Kd", "10h", "A♠").</summary>
    public static ViewModel Type(ViewModel vm, string text, double now)
    {
        foreach (char c in text)
        {
            vm = Type(vm, c, now);
        }

        return vm;
    }

    /// <summary>
    /// Types one character. Whitespace separates cards. A rank (2–9, T, J, Q, K, A, or "10") waits for its suit
    /// (s h d c or ♠ ♥ ♦ ♣, any case); the complete card is placed at once like a deck click. Anything else, or a
    /// card already in a slot, is rejected: the buffer empties and the entry shows the message for
    /// <see cref="ErrorFlashSeconds"/>. Rejections never change the slots or the selection.
    /// </summary>
    public static ViewModel Type(ViewModel vm, char c, double now)
    {
        if (char.IsWhiteSpace(c))
        {
            return vm.TypedBuffer.Length == 0 && !vm.EntrySeparatorPending ? vm : vm with { TypedBuffer = "", EntrySeparatorPending = false };
        }

        string buffer = vm.TypedBuffer + char.ToUpperInvariant(c);
        if (buffer == "1" || buffer == "10" || (buffer.Length == 1 && RankOf(buffer[0]) > 0))
        {
            return vm with { TypedBuffer = buffer, EntryError = null, EntrySeparatorPending = false };
        }

        int rank = buffer.StartsWith("10", StringComparison.Ordinal) ? 10 : RankOf(buffer[0]);
        string suitPart = buffer.StartsWith("10", StringComparison.Ordinal) ? buffer[2..] : buffer[1..];
        Suit? suit = suitPart.Length == 1 ? SuitOf(suitPart[0]) : null;
        if (rank == 0 || suit is null)
        {
            return Reject(vm, "Not a card: " + buffer, now);
        }

        var card = new Card(rank, suit.Value);
        if (SlotOf(vm, card) >= 0)
        {
            return Reject(vm, $"{SceneBuilder.RankLabel(card)}{SuitGlyphs[(int)card.Suit]} is already in use", now);
        }

        var placed = Pick(vm, card);
        return placed with { TypedBuffer = "", EntryError = null, EntrySeparatorPending = true };
    }

    /// <summary>Clears the entry error once fixed-step time reaches its end.</summary>
    public static ViewModel Tick(ViewModel vm, double now) =>
        vm.EntryError is not null && now >= vm.EntryErrorUntil ? vm with { EntryError = null } : vm;

    // =====================================================================================================
    // helpers
    // =====================================================================================================

    private static ViewModel Reject(ViewModel vm, string message, double now) => vm with
    {
        TypedBuffer = "",
        EntryError = message,
        EntryErrorUntil = now + ErrorFlashSeconds,
        EntrySeparatorPending = false,
    };

    /// <summary>
    /// The Odds | Feel switch (index 0 = Odds, 1 = Feel). A selected preset is re-applied in the new style; a custom
    /// range keeps its instance. The same style, or an index outside 0/1, returns the same instance.
    /// </summary>
    private static ViewModel SetPresetStyle(ViewModel vm, int index)
    {
        if (index is not (0 or 1))
        {
            return vm;
        }

        var style = index == 1 ? PresetStyle.Feel : PresetStyle.Odds;
        if (style == vm.PresetStyle)
        {
            return vm;
        }

        int preset = vm.RangePresetIndex;
        var next = vm with { PresetStyle = style };
        return preset >= 0 ? next with { OpponentRange = Range.Preset(Range.PresetNames[preset], style) } : next;
    }

    private static ViewModel NoSeparator(ViewModel vm) => vm.EntrySeparatorPending ? vm with { EntrySeparatorPending = false } : vm;

    private static ViewModel ToggleKnown(ViewModel vm)
    {
        bool on = !vm.KnownOn;
        var slots = Set(Set(vm.Slots, ViewModel.Known1, null), ViewModel.Known2, null);
        var changed = vm with { KnownOn = on, WithPartner = false, Slots = slots };
        return changed with { SelectedSlot = on ? ViewModel.Known1 : NextEmpty(changed, -1) };
    }

    /// <summary>The stepper and + / −: Opponents clamped to 0..9, ignored in heads-up (stepper disabled).</summary>
    private static ViewModel Step(ViewModel vm, int delta)
    {
        if (vm.HeadsUp)
        {
            return vm;
        }

        int n = Math.Clamp(vm.Opponents + delta, 0, SimulationSetup.MaxRandomOpponents);
        return n == vm.Opponents ? vm : vm with { Opponents = n };
    }

    /// <summary>Run/Stop: Running ↔ Paused; nothing while blocked or after an exact run finished.</summary>
    private static ViewModel RunStop(ViewModel vm) => vm.RunState switch
    {
        RunState.Running => vm with { RunState = RunState.Paused },
        RunState.Paused => vm with { RunState = RunState.Running },
        _ => vm,
    };

    /// <summary>Clear card: empties <see cref="ClearCardTarget"/> and selects it (same instance when disabled).</summary>
    private static ViewModel ClearCard(ViewModel vm)
    {
        int t = ClearCardTarget(vm);
        return t < 0 ? vm : vm with { Slots = Set(vm.Slots, t, null), SelectedSlot = t };
    }

    /// <summary>Clear board: empties Flop 1 to River and selects Flop 1 (same instance when disabled).</summary>
    private static ViewModel ClearBoard(ViewModel vm)
    {
        if (!CanClear(vm, ClearButton.Board))
        {
            return vm;
        }

        var slots = vm.Slots;
        foreach (int i in BoardSlots())
        {
            slots = Set(slots, i, null);
        }

        return vm with { Slots = slots, SelectedSlot = ViewModel.Flop1 };
    }

    /// <summary>Clear all: empties every slot and selects You 1 (same instance when disabled).</summary>
    private static ViewModel ClearAll(ViewModel vm) => !CanClear(vm, ClearButton.All)
        ? vm
        : vm with { Slots = new Card?[ViewModel.SlotCount], SelectedSlot = ViewModel.You1 };

    /// <summary>Known 1 and Known 2 only take cards while the known hand is on.</summary>
    private static bool IsSelectable(ViewModel vm, int slot) =>
        slot is >= 0 and < ViewModel.SlotCount && (vm.KnownOn || slot is not (ViewModel.Known1 or ViewModel.Known2));

    private static int SlotOf(ViewModel vm, Card card)
    {
        for (int i = 0; i < ViewModel.SlotCount; i++)
        {
            if (vm.Slots[i] == card)
            {
                return i;
            }
        }

        return -1;
    }

    private static Card?[] Set(IReadOnlyList<Card?> slots, int index, Card? card)
    {
        var copy = new Card?[ViewModel.SlotCount];
        for (int i = 0; i < copy.Length; i++)
        {
            copy[i] = slots[i];
        }

        copy[index] = card;
        return copy;
    }

    private static int IndexOf(IReadOnlyList<int> order, int slot)
    {
        for (int i = 0; i < order.Count; i++)
        {
            if (order[i] == slot)
            {
                return i;
            }
        }

        return -1;
    }

    private static int RankOf(char c) => c switch
    {
        'A' => 14,
        'K' => 13,
        'Q' => 12,
        'J' => 11,
        'T' => 10,
        >= '2' and <= '9' => c - '0',
        _ => 0,
    };

    private static Suit? SuitOf(char c) => char.ToLowerInvariant(c) switch
    {
        's' or '♠' => Suit.Spades,
        'h' or '♥' => Suit.Hearts,
        'd' or '♦' => Suit.Diamonds,
        'c' or '♣' => Suit.Clubs,
        _ => null,
    };
}
