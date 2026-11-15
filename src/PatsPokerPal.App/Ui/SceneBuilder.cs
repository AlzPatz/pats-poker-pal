using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Ui;

/// <summary>
/// Builds the whole 1280×800 frame as draw ops from a <see cref="ViewModel"/>: a pure function with no Yak2D
/// calls. Geometry comes from <see cref="Layout"/> and the mock's CSS (docs/ui-mock/index.html); fonts are only
/// used to measure text.
/// </summary>
public sealed class SceneBuilder
{
    private const int Layer = 0;

    private static readonly Suit[] DeckRows = [Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs];

    private readonly FontSet _fonts;
    private List<DrawOp> _ops = [];
    private List<HitRegion> _hits = [];
    private float _opacity = 1f;

    public SceneBuilder(FontSet fonts)
    {
        _fonts = fonts;
    }

    public IReadOnlyList<DrawOp> Build(ViewModel vm) => BuildScene(vm).Ops;

    /// <summary>The frame's draw ops plus the hit regions of every widget that takes input, in draw order.</summary>
    public Scene BuildScene(ViewModel vm)
    {
        _ops = [];
        _hits = [];
        _opacity = 1f;
        Rect(new RectF(0, 0, WindowLayout.VirtualWidth, WindowLayout.VirtualHeight), Theme.Bg);
        TopBar(vm);
        DealPanel(vm);
        DeckPanel(vm);
        OddsPanel(vm);
        return new Scene(_ops, _hits);
    }

    private void Hit(HitKind kind, RectF r, int index = 0) => _hits.Add(new HitRegion(new HitTarget(kind, index), r));

    // =====================================================================================================
    // top bar
    // =====================================================================================================

    private void TopBar(ViewModel vm)
    {
        var bar = Layout.TopBar;
        Rect(bar, Theme.BarBg);
        Rect(new RectF(0, bar.Bottom - 1, bar.W, 1), Theme.Border);
        float cy = (bar.H - 1) / 2f;

        // Logo tile with a white spade.
        var logo = new RectF(Layout.TopBarPaddingX, MathF.Round(cy - 14), 28, 28);
        RRect(logo, 8, Theme.You);
        Sprite(CardAtlas.SuitMaskKey(Suit.Spades, 16), new RectF(logo.CentreX - 8, logo.CentreY - 8, 16, 16), Theme.White);

        float x = logo.Right + Layout.TopBarGap;
        Text(Theme.AppName, "Pat's Poker Pal", x, cy - 10, Theme.Text);
        x += Measure(Theme.AppName, "Pat's Poker Pal") + Layout.TopBarGap - 8;
        Text(Theme.Caption12, "Hold'em odds", x, cy - 10, Theme.Text3);
        x += Measure(Theme.Caption12, "Hold'em odds") + Layout.TopBarGap;

        // Mode chip.
        var (bold, rest) = vm.ModeChip();
        string restText = $"{rest} · {vm.StageText()}";
        float boldW = Measure(Theme.Caption12Bold, bold);
        float chipW = 1 + 12 + boldW + 8 + Measure(Theme.Caption12, restText) + 12 + 1;
        Bordered(new RectF(x, cy - 14, chipW, 28), 14, Theme.Surface2, Theme.Border);
        Text(Theme.Caption12Bold, bold, x + 13, cy - 10, Theme.Text);
        Text(Theme.Caption12, restText, x + 13 + boldW + 8, cy - 10, Theme.Text2);

        // Run / Stop button, right-aligned.
        string label = "▶ Run";
        string? kbd = null;
        var kind = ButtonKind.Default;
        bool disabled = false;
        switch (vm.RunState)
        {
            case RunState.Running:
                label = "■ Stop";
                kbd = "Space";
                break;
            case RunState.Paused:
                kbd = "Space";
                kind = ButtonKind.Primary;
                break;
            default:
                disabled = true;
                break;
        }

        float buttonW = ButtonWidth(label, kbd, 14);
        float bx = bar.W - Layout.TopBarPaddingX - buttonW;
        var runRect = new RectF(bx, cy - 18, buttonW, 36);
        Button(runRect, label, kbd, kind, disabled);
        if (!disabled)
        {
            Hit(HitKind.RunStop, runRect);
        }

        // Status dot + text.
        float statusTextW = Measure(Theme.Body13, vm.StatusText);
        float sx = bx - Layout.TopBarGap - (8 + 8 + statusTextW);
        var dotColour = vm.RunState switch
        {
            RunState.Running => Theme.Win,
            RunState.ExactFinished => Theme.You,
            RunState.Blocked => Theme.Warn,
            _ => Theme.Text3,
        };
        if (vm.RunState == RunState.Running)
        {
            Circle(sx + 4, cy, 8, Theme.Win.WithAlpha(Theme.RunningHaloAlpha));
        }

        Circle(sx + 4, cy, 4, dotColour);
        Text(Theme.Body13, vm.StatusText, sx + 16, cy - 10, Theme.Text2);

        // Running sweep: a 240 px green gradient along the bar's bottom, at the mock's shot position (left 520).
        if (vm.RunState == RunState.Running)
        {
            const int segments = 40;
            const float sweepX = 520, sweepW = 240;
            float segW = sweepW / segments;
            for (int i = 0; i < segments; i++)
            {
                float t = (i + 0.5f) / segments;
                float a = 1f - MathF.Abs(t - 0.5f) * 2f;
                Rect(new RectF(sweepX + i * segW, bar.Bottom - 1, segW, 2), Theme.Win.WithAlpha(a));
            }
        }
    }

    // =====================================================================================================
    // deal panel
    // =====================================================================================================

    private void DealPanel(ViewModel vm)
    {
        Panel(Layout.DealPanel);

        // Hover preview: while the pointer is over an enabled clear button, the filled slots it would clear dim.
        var dim = vm.HoverClear != ClearButton.None && InputController.CanClear(vm, vm.HoverClear)
            ? new HashSet<int>(InputController.ClearedSlots(vm, vm.HoverClear))
            : new HashSet<int>();

        // You.
        GroupLabel(Layout.LeftInnerX, "You", Theme.You);
        Slot(vm, ViewModel.You1, off: false, dim.Contains(ViewModel.You1));
        Slot(vm, ViewModel.You2, off: false, dim.Contains(ViewModel.You2));
        Rect(new RectF(208, Layout.SeparatorTop, 1, Layout.SeparatorBottom - Layout.SeparatorTop), Theme.Border);

        // Known hand.
        float kx = Layout.Slots[ViewModel.Known1].X;
        var knownColour = vm.KnownOn ? (vm.WithPartner ? Theme.Partner : Theme.Known) : Theme.BorderStrong;
        GroupLabel(kx, vm.IsPartnerMode ? "Partner" : "Known hand", knownColour);
        float knownRight = vm.KnownOn ? Layout.KnownGroupRightOn : Layout.KnownGroupRightOff;
        var switchRect = new RectF(knownRight - Layout.SwitchWidth, Layout.GroupLabelY + 1, Layout.SwitchWidth, Layout.SwitchHeight);
        Switch(switchRect, vm.KnownOn, knownColour);
        Hit(HitKind.KnownSwitch, switchRect);
        if (vm.KnownOn)
        {
            Slot(vm, ViewModel.Known1, off: false, dim.Contains(ViewModel.Known1));
            Slot(vm, ViewModel.Known2, off: false, dim.Contains(ViewModel.Known2));
            Segment(Layout.Slots[ViewModel.Known1].Y, "Against you", "heads-up", !vm.WithPartner, Theme.Known);
            Hit(HitKind.Against, SegmentRect(Layout.Slots[ViewModel.Known1].Y));
            Segment(Layout.Slots[ViewModel.Known1].Y + Layout.SegmentHeight + Layout.SegmentGap, "With you",
                "partner · team", vm.WithPartner, Theme.Partner);
            Hit(HitKind.With, SegmentRect(Layout.Slots[ViewModel.Known1].Y + Layout.SegmentHeight + Layout.SegmentGap));
        }
        else
        {
            // Off slots take no input (design notes: "off: no input"); the button over them turns the hand on.
            Slot(vm, ViewModel.Known1, off: true);
            Slot(vm, ViewModel.Known2, off: true);
            const string add = "+ Known hand";
            float w = ButtonWidth(add, null, 14);
            var addRect = new RectF(kx + 24, Layout.Slots[ViewModel.Known1].CentreY - 18, w, 36);
            Button(addRect, add, null, ButtonKind.Default, false);
            Hit(HitKind.AddKnown, addRect);
        }

        float sepX = knownRight + 20;
        Rect(new RectF(sepX, Layout.SeparatorTop, 1, Layout.SeparatorBottom - Layout.SeparatorTop), Theme.Border);

        // Random opponents (40% in heads-up).
        float ox = sepX + 21;
        WithOpacity(vm.HeadsUp ? Theme.DisabledAlpha : 1f, () =>
        {
            GroupLabel(ox, "Random opponents", Theme.Opp);
            float y = Layout.StepperY;
            var minus = new RectF(ox, y, Layout.StepperButton, Layout.StepperButton);
            Bordered(minus, 8, Theme.Surface2, Theme.BorderStrong);
            Rect(new RectF(minus.CentreX - 5, minus.CentreY - 0.75f, 10, 1.5f), Theme.Text);
            Text(Theme.Count, vm.ShownOpponents.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ox + Layout.StepperButton + Layout.StepperGap + Layout.StepperCountWidth / 2f, y, Theme.Text, Align.Centre);
            var plus = new RectF(ox + Layout.StepperButton + 2 * Layout.StepperGap + Layout.StepperCountWidth, y,
                Layout.StepperButton, Layout.StepperButton);
            Bordered(plus, 8, Theme.Surface2, Theme.BorderStrong);
            Rect(new RectF(plus.CentreX - 5, plus.CentreY - 0.75f, 10, 1.5f), Theme.Text);
            Rect(new RectF(plus.CentreX - 0.75f, plus.CentreY - 5, 1.5f, 10), Theme.Text);

            // The stepper and pips take input only when enabled (disabled at 40% in heads-up).
            if (!vm.HeadsUp)
            {
                Hit(HitKind.OpponentMinus, minus);
                Hit(HitKind.OpponentPlus, plus);
            }

            for (int i = 0; i < 9; i++)
            {
                var pip = new RectF(ox + i * Layout.PipPitch, Layout.PipY, Layout.PipSize, Layout.PipSize);
                if (!vm.HeadsUp)
                {
                    Hit(HitKind.Pip, pip, i + 1);
                }

                if (i < vm.ShownOpponents)
                {
                    RRect(pip, Layout.PipSize / 2f, Theme.Opp);
                }
                else
                {
                    Ring(pip, Layout.PipSize / 2f, 1.5f, Theme.BorderStrong);
                }
            }

            string note = vm.HeadsUp ? "Off in heads-up: you play the known hand only." : "Two unseen cards each";
            float ny = Layout.OpponentNoteY;
            foreach (string line in Wrap(Theme.Caption12Tight, note, Layout.OpponentGroupWidth))
            {
                Text(Theme.Caption12Tight, line, ox, ny, Theme.Text3);
                ny += 16;
            }
        });

        RangeStrip(vm);

        // Board.
        Text(Theme.Caps, "Flop", Layout.Slots[ViewModel.Flop1].X, Layout.BoardLabelY, Theme.Text3);
        Text(Theme.Caps, "Turn", Layout.Slots[ViewModel.Turn].X, Layout.BoardLabelY, Theme.Text3);
        Text(Theme.Caps, "River", Layout.Slots[ViewModel.River].X, Layout.BoardLabelY, Theme.Text3);
        for (int i = ViewModel.Flop1; i <= ViewModel.River; i++)
        {
            Slot(vm, i, off: false, dim.Contains(i));
        }

        // Clear buttons and the warn line.
        ClearButtons(vm);

        string? gate = vm.Gate();
        if (gate is not null && vm.AnyCard)
        {
            var warn = Layout.WarnLine;
            Bordered(warn, 8, Theme.Warn.WithAlpha(Theme.WarnFillAlpha), Theme.Warn.WithAlpha(Theme.WarnBorderAlpha));
            Text(Theme.Body13Line16, "▲ " + gate, warn.X + 13, warn.CentreY - 8, Theme.Warn);
        }
    }

    /// <summary>
    /// The CLEAR label and the Card / Board / All buttons with their key hints (clear-mock shape.md): Default chrome,
    /// Surface3 on hover, Surface with a 1 px Bg top line and the content 1 px lower while held over, and the button
    /// and its hint at <see cref="Theme.DisabledAlpha"/> with no hover or held look when disabled. Every button keeps
    /// its hit region; <see cref="InputController.Click"/> ignores a disabled one.
    /// </summary>
    private void ClearButtons(ViewModel vm)
    {
        const float w = Layout.ClearButtonWidth;
        const float h = Layout.ClearButtonHeight;
        const float gap = Layout.ClearButtonGap;
        float x0 = Layout.LeftInnerRight - 3 * w - 2 * gap; // 480, the right edge on LeftInnerRight (740)
        Text(Theme.Caps, "Clear", x0, Layout.ClearLabelY, Theme.Text3);

        (ClearButton Button, HitKind Kind, string Label, string Hint)[] buttons =
        [
            (ClearButton.Card, HitKind.ClearCard, "Card", "Bksp"),
            (ClearButton.Board, HitKind.ClearBoard, "Board", "Ctrl Bksp"),
            (ClearButton.All, HitKind.ClearAll, "All", "Shift Bksp"),
        ];
        for (int i = 0; i < buttons.Length; i++)
        {
            var (button, kind, label, hint) = buttons[i];
            var r = new RectF(x0 + i * (w + gap), Layout.ClearRowY, w, h);
            Hit(kind, r);
            bool enabled = InputController.CanClear(vm, button);
            bool hover = enabled && vm.HoverClear == button;
            bool pressed = hover && vm.PressedClear == button;
            WithOpacity(enabled ? 1f : Theme.DisabledAlpha, () =>
            {
                float dy = 0;
                if (pressed)
                {
                    // Held: Surface fill with a 1 px Bg line inside the top edge (the fill offset 1 px down).
                    var inner = r.Inflate(-1);
                    RRect(inner, 7, Theme.Bg);
                    RRect(new RectF(inner.X, inner.Y + 1, inner.W, inner.H - 1), 7, Theme.Surface);
                    Ring(r, 8, 1, Theme.BorderStrong);
                    dy = 1;
                }
                else
                {
                    Bordered(r, 8, hover ? Theme.Surface3 : Theme.Surface2, Theme.BorderStrong);
                }

                // Pictogram 6 px left of the label, the pair centred in the button.
                float iconW = ClearIconWidth(button);
                float labelW = Measure(Theme.Button13, label);
                float ix = r.X + (r.W - (iconW + 6 + labelW)) / 2f;
                ClearIcon(button, ix, r.CentreY + dy);
                Text(Theme.Button13, label, ix + iconW + 6, r.CentreY - 10 + dy, Theme.Text);

                Text(Theme.Kbd, hint, r.CentreX, Layout.ClearHintY, Theme.Text3, Align.Centre);
            });
        }
    }

    /// <summary>The pictogram widths: Card one 9 px card, Board three 6 px cards (gap 2), All three 5 px cards (gap 1.5).</summary>
    private static float ClearIconWidth(ClearButton button) => button switch
    {
        ClearButton.Card => 9,
        ClearButton.Board => 3 * 6 + 2 * 2,
        _ => 3 * 5 + 2 * 1.5f,
    };

    /// <summary>
    /// A clear button's pictogram as Text2 rounded-rect outlines (no glyphs), left edge <paramref name="x"/>, centred
    /// on <paramref name="cy"/>: Card one 9×12 card; Board three 6×9 cards; All two 5×6.5 cards over three.
    /// </summary>
    private void ClearIcon(ClearButton button, float x, float cy)
    {
        switch (button)
        {
            case ClearButton.Card:
                Ring(new RectF(x, cy - 6, 9, 12), 2, 1.5f, Theme.Text2);
                break;
            case ClearButton.Board:
                for (int k = 0; k < 3; k++)
                {
                    Ring(new RectF(x + k * (6 + 2), cy - 4.5f, 6, 9), 2, 1.5f, Theme.Text2);
                }

                break;
            default:
            {
                const float cw = 5, ch = 6.5f, g = 1.5f;
                float top = cy - (2 * ch + g) / 2f;
                float topX = x + (3 * cw + 2 * g - (2 * cw + g)) / 2f;
                for (int k = 0; k < 2; k++)
                {
                    Ring(new RectF(topX + k * (cw + g), top, cw, ch), 1.5f, 1.25f, Theme.Text2);
                }

                for (int k = 0; k < 3; k++)
                {
                    Ring(new RectF(x + k * (cw + g), top + ch + g, cw, ch), 1.5f, 1.25f, Theme.Text2);
                }

                break;
            }
        }
    }

    /// <summary>
    /// The "They play" strip (index.html rangeBar): preset pills lit from the view model, the Edit/Custom pill that
    /// opens the range tab, and the Bluffing slider at <see cref="ViewModel.BluffPercent"/>. Off at 40% in heads-up
    /// (no hit regions); the slider is also at 40% and takes no input under Any two.
    /// </summary>
    private void RangeStrip(ViewModel vm)
    {
        float y = Layout.RangeBarY;
        float cy = y + Layout.RangeBarHeight / 2f;
        bool headsUp = vm.HeadsUp;
        bool sliderOn = !headsUp && !vm.OpponentRange.IsAnyTwo;
        WithOpacity(headsUp ? Theme.DisabledAlpha : 1f, () =>
        {
            string cap = headsUp ? "Range: off in heads-up" : "They play";
            float capW = headsUp ? 150 : 70;
            Text(Theme.Caps, cap, Layout.LeftInnerX, cy - 8, Theme.Text3);

            // The slider group is right-aligned (margin-left: auto), so place it first.
            float capBluffW = Measure(Theme.Caps, "Bluffing");
            float total = capBluffW + 10 + Layout.BluffSliderWidth + 10 + 34;
            float bx = Layout.LeftInnerRight - total;

            // Preset pills, then Edit (or Custom when the range matches no preset).
            int preset = vm.RangePresetIndex;
            var pills = new (string Bold, string Tail, string Tag, bool On, HitKind Kind, int Index)[5];
            for (int i = 0; i < 4; i++)
            {
                string tail = i == 0 ? "" : " " + ViewModel.RangePresetPercents[i].ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";

                // " · feel" on the lit Loose/Standard/Tight pill while Feel is on (RangePresetTag is "" otherwise).
                string tag = i is >= 1 and <= 3 && preset == i ? vm.RangePresetTag : "";
                pills[i] = (ViewModel.RangePresetLabels[i], tail, tag, preset == i, HitKind.RangePreset, i);
            }

            pills[4] = (vm.IsCustomRange ? "Custom" : "Edit", " ▸", "", vm.IsCustomRange || vm.RangeTabOpen, HitKind.RangeTab, 0);

            // Shrink the pill padding (never the labels) if "Custom" would run into the slider group.
            float x = Layout.LeftInnerX + capW + 10;
            float textW = 0;
            foreach (var p in pills)
            {
                textW += Measure(Theme.Medium12, p.Bold) + Measure(TailStyle(p.Tail), p.Tail) + Measure(Theme.RangePresetPercent, p.Tag);
            }

            float available = bx - 10 - x - 4 * 4 - 5 * 2;
            float pad = MathF.Max(4, MathF.Min(10, (available - textW) / 10f));
            foreach (var (bold, rest, tag, on, kind, index) in pills)
            {
                float bw = Measure(Theme.Medium12, bold);
                var restStyle = TailStyle(rest);
                float tailW = Measure(restStyle, rest);
                float w = 1 + pad + bw + tailW + Measure(Theme.RangePresetPercent, tag) + pad + 1;
                var r = new RectF(x, cy - 15, w, 30);
                Bordered(r, 8, on ? Theme.Opp.WithAlpha(Theme.PillOnAlpha) : Theme.Surface2, on ? Theme.Opp : Theme.Border);
                Text(Theme.Medium12, bold, x + 1 + pad, cy - 8, Theme.Text);
                if (rest.Length > 0)
                {
                    Text(restStyle, rest, x + 1 + pad + bw, cy - 8, on ? Theme.Text : Theme.Text2);
                }

                if (tag.Length > 0)
                {
                    Text(Theme.RangePresetPercent, tag, x + 1 + pad + bw + tailW, cy - 7, Theme.Text3);
                }

                if (!headsUp)
                {
                    Hit(kind, r, index);
                }

                x += w + 4;
            }

            // Bluffing slider (index.html .slider): 4 px track, amber fill and a white knob with an amber halo.
            WithOpacity(vm.OpponentRange.IsAnyTwo ? Theme.DisabledAlpha : 1f, () =>
            {
                float bluff = vm.BluffPercent;
                const float w = Layout.BluffSliderWidth;
                Text(Theme.Caps, "Bluffing", bx, cy - 8, Theme.Text3);
                float sx = bx + capBluffW + 10;
                RRect(new RectF(sx, cy - 2, w, 4), 2, Theme.BorderStrong);
                if (bluff > 0)
                {
                    RRect(new RectF(sx, cy - 2, w * bluff / 100f, 4), 2, Theme.Tie);
                }

                Circle(sx + w * bluff / 100f, cy, 10, Theme.Tie.WithAlpha(0.25f));
                Circle(sx + w * bluff / 100f, cy, 7, Theme.White);

                // A setting, not a computed probability: a whole percent, not PercentFormat.
                Text(Theme.Bluff, vm.BluffPercent.ToString(System.Globalization.CultureInfo.InvariantCulture) + "%",
                    sx + w + 10, cy - 10, Theme.Tie);

                if (sliderOn)
                {
                    // 21 bands over the 18 px slider box: band k (value 5k) covers the x where the mock's
                    // Math.round(frac·20)·5 gives 5k, i.e. sx + (k ± 0.5)·4.8, clipped to the track.
                    int steps = 100 / Layout.BluffStep;
                    float band = w / steps;
                    for (int k = 0; k <= steps; k++)
                    {
                        float x0 = MathF.Max(sx, sx + (k - 0.5f) * band);
                        float x1 = MathF.Min(sx + w, sx + (k + 0.5f) * band);
                        Hit(HitKind.BluffSlider, new RectF(x0, cy - 9, x1 - x0, 18), k * Layout.BluffStep);
                    }
                }
            });
        });
    }

    private static TextStyle TailStyle(string tail) => tail == " ▸" ? Theme.Caption11 : Theme.Medium12;

    private void GroupLabel(float x, string text, Rgba swatch)
    {
        float cy = Layout.GroupLabelY + Layout.GroupLabelHeight / 2f;
        RRect(new RectF(x, cy - 4, 8, 8), 2, swatch);
        Text(Theme.Caps, text, x + 16, cy - 8, Theme.Text3);
    }

    private void Switch(RectF r, bool on, Rgba onColour)
    {
        RRect(r, r.H / 2f, on ? onColour : Theme.BorderStrong);
        float knobX = r.X + (on ? 14 : 2);
        RRect(new RectF(knobX, r.Y + 2, 14, 14), 7, on ? Theme.White : Theme.Text2);
    }

    private static RectF SegmentRect(float y) => new(Layout.SegmentX, y, Layout.SegmentWidth, Layout.SegmentHeight);

    private void Segment(float y, string title, string sub, bool on, Rgba colour)
    {
        var r = SegmentRect(y);
        Bordered(r, 8, on ? colour.WithAlpha(Theme.SegmentOnAlpha) : Theme.Surface2, on ? colour : Theme.Border);
        Text(Theme.Button13Line16, title, r.X + 11, r.Y + 7, Theme.Text);
        Text(Theme.Medium12, sub, r.X + 11, r.Y + 23, Theme.Text2);
    }

    /// <summary>
    /// A card slot with its draw-time states: empty, hover, selected ring, filled, off. <paramref name="dim"/> draws a
    /// filled slot's drop line and card at <see cref="Theme.OffAlpha"/> (the clear buttons' hover preview).
    /// </summary>
    private void Slot(ViewModel vm, int index, bool off, bool dim = false)
    {
        var r = Layout.Slots[index];
        var card = vm.Slots[index];
        bool selected = vm.SelectedSlot == index && !off;
        bool hover = vm.HoverSlot == index && !off;
        if (!off)
        {
            Hit(HitKind.Slot, r, index);
        }

        WithOpacity(off ? Theme.OffAlpha : 1f, () =>
        {
            if (card is null)
            {
                if (selected)
                {
                    RRect(r, Layout.SlotRadius, Theme.Surface2);
                    Text(Theme.SlotLabel, "next card", r.CentreX, r.CentreY - 8, Theme.YouHi, Align.Centre);
                }
                else
                {
                    Sprite(hover ? CardAtlas.SlotEmptyHover : CardAtlas.SlotEmpty, r, Theme.White);
                }
            }
            else
            {
                string face = CardAtlas.Slot(card.Value);
                WithOpacity(dim ? Theme.OffAlpha : 1f, () =>
                {
                    RRect(r.Offset(0, 2), Layout.SlotRadius, Theme.Black.WithAlpha(Theme.DropLineAlpha));
                    Sprite(face, r, Theme.White);
                });
                if (hover)
                {
                    var x = new RectF(r.Right - 12, r.Y - 8, 20, 20);
                    Hit(HitKind.SlotClear, x, index);
                    RRect(x, 10, Theme.BorderStrong);
                    RRect(x.Inflate(-1), 9, Theme.Surface3);
                    Text(Theme.Caption12Tight, "✕", x.CentreX, x.CentreY - 8, Theme.Text2, Align.Centre);
                }
            }

            if (selected)
            {
                var ring = r.Inflate(Layout.SelectionRingOutset);
                Ring(ring.Inflate(Layout.SelectionGlowWidth), Layout.SelectionRingRadius + Layout.SelectionGlowWidth,
                    Layout.SelectionGlowWidth, Theme.You.WithAlpha(Theme.SelectionGlowAlpha));
                Ring(ring, Layout.SelectionRingRadius, Layout.SelectionRingThickness, Theme.You);
            }
        });
    }

    // =====================================================================================================
    // deck panel
    // =====================================================================================================

    private void DeckPanel(ViewModel vm)
    {
        Panel(Layout.DeckPanel);
        float y = Layout.DeckHeadY;
        float cy = y + Layout.DeckHeadHeight / 2f;

        // Deck | Opponent range tabs; the on tab follows RangeTabOpen.
        float deckW = Measure(Theme.Caps, "Deck");
        float rangeW = Measure(Theme.Caps, "Opponent range");
        float tabsW = 1 + 2 + (12 + deckW + 12) + 2 + (12 + rangeW + 12) + 2 + 1;
        Bordered(new RectF(Layout.LeftInnerX, y, tabsW, Layout.DeckHeadHeight), 8, Theme.Surface2, Theme.Border);
        var deckTab = new RectF(Layout.LeftInnerX + 3, y + 3, 24 + deckW, 30);
        var rangeTab = new RectF(deckTab.Right + 2, y + 3, 24 + rangeW, 30);
        RRect(vm.RangeTabOpen ? rangeTab : deckTab, 6, Theme.Surface3);
        Text(Theme.Caps, "Deck", deckTab.X + 12, cy - 8, vm.RangeTabOpen ? Theme.Text3 : Theme.Text);
        Text(Theme.Caps, "Opponent range", rangeTab.X + 12, cy - 8, vm.RangeTabOpen ? Theme.Text : Theme.Text3);
        Hit(HitKind.DeckTab, deckTab);
        Hit(HitKind.RangeTab, rangeTab);

        if (vm.RangeTabOpen)
        {
            RangeEditor(vm, Layout.LeftInnerX + tabsW + 12, cy);
            return;
        }

        // Typed-entry field ('›' is not baked; '>' stands in): placeholder when idle, the typed buffer with a caret
        // and an accent border while typing, and a red border with the message inline for a rejected card
        // (design notes, "Card entry").
        float ex = Layout.LeftInnerX + tabsW + 12;
        var entry = new RectF(ex, y, Layout.LeftInnerRight - ex, Layout.DeckHeadHeight);
        var entryBorder = vm.EntryError is not null ? Theme.Error
            : vm.TypedBuffer.Length > 0 ? Theme.You
            : Theme.BorderStrong;
        Bordered(entry, 8, Theme.Surface2, entryBorder);
        Text(Theme.Entry, ">", ex + 13, cy - 10, Theme.Text3);
        float tx = ex + 13 + Measure(Theme.Entry, ">") + 8;
        if (vm.EntryError is not null || vm.TypedBuffer.Length > 0)
        {
            Text(Theme.Entry, vm.TypedBuffer, tx, cy - 10, Theme.Text);
            float bufferW = vm.TypedBuffer.Length > 0 ? Measure(Theme.Entry, vm.TypedBuffer) : 0;
            if (vm.EntryError is not null)
            {
                Text(Theme.Entry, vm.EntryError, tx + bufferW + (bufferW > 0 ? 12 : 0), cy - 10, Theme.ErrorText);
            }
            else
            {
                Rect(new RectF(tx + bufferW + 1, cy - 8, 1, 16), Theme.You); // caret
            }
        }
        else
        {
            string slotName = vm.SelectedSlot >= 0 ? ViewModel.SlotNames[vm.SelectedSlot] : "the next slot";
            Text(Theme.Entry, $"Type cards into {slotName}…  e.g.  As Kd  10h  qc", tx, cy - 10, Theme.Text3);
        }

        // 13×4 deck: rows ♠ ♥ ♦ ♣, columns A → 2. Every cell is clickable (a used card selects its slot).
        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 13; column++)
            {
                var card = new Card(Card.MaxRank - column, DeckRows[row]);
                var cell = Layout.DeckCell(row, column);
                Hit(HitKind.DeckCard, cell, card.Index);
                DeckCell(vm, card, cell);
            }
        }
    }

    private void DeckCell(ViewModel vm, Card card, RectF cell)
    {
        var owner = vm.OwnerOf(card);
        bool hover = vm.HoverDeckCard == card;
        if (owner != CardOwner.None)
        {
            // Used: flat cell, rank and suit in the lifted suit colour, owner dot bottom-left.
            if (hover)
            {
                RRect(cell.Inflate(1), Layout.DeckCellRadius + 1, Theme.BorderStrong);
            }

            RRect(cell, Layout.DeckCellRadius, Theme.Used);
            var glyph = UsedGlyphColour(card.Suit);
            Text(Theme.UsedRank, RankLabel(card), cell.X + 6, cell.Y + 2, glyph);
            Sprite(CardAtlas.SuitMaskKey(card.Suit, 20), new RectF(cell.Right - 25, cell.Bottom - 25, 20, 20), glyph);
            var dot = owner switch
            {
                CardOwner.You => Theme.You,
                CardOwner.Known => Theme.Known,
                CardOwner.Partner => Theme.Partner,
                _ => Theme.BoardOwner,
            };
            RRect(new RectF(cell.X + 6, cell.Bottom - 14, 8, 8), 4, dot);
            return;
        }

        if (hover)
        {
            // Hover: lift 2 px, 2 px accent outline and a soft offset shadow (two translucent layers, no blur).
            var lifted = cell.Offset(0, -2);
            RRect(lifted.Offset(0, 4).Inflate(3), Layout.DeckCellRadius + 3, Theme.Black.WithAlpha(0.12f));
            RRect(lifted.Offset(0, 4).Inflate(1), Layout.DeckCellRadius + 1, Theme.Black.WithAlpha(0.2f));
            Sprite(CardAtlas.Deck(card), lifted, Theme.White);
            Ring(lifted.Inflate(2), Layout.DeckCellRadius + 2, 2, Theme.You);
            return;
        }

        Sprite(CardAtlas.Deck(card), cell, Theme.White);
    }

    /// <summary>
    /// The Opponent range tab (index.html deckhead and rangeEditor): the header "Tight · 134 combos · 10.1% of
    /// hands" with a ghost Done button, the 13×13 grid (pairs on the diagonal, suited above, offsuit below; lit
    /// classes in the opponent slate), and the side column with the count, notes, the Odds | Feel switch with its
    /// caption, and the 2×2 preset buttons.
    /// </summary>
    private void RangeEditor(ViewModel vm, float headerX, float cy)
    {
        var range = vm.OpponentRange;

        // Header: the label in bold text, the rest in text-2; Done right-aligned (back to the Deck tab).
        string label = vm.RangeLabel;
        Text(Theme.Button13, label, headerX, cy - 10, Theme.Text);
        Text(Theme.Body13, vm.RangeHeaderText[label.Length..], headerX + Measure(Theme.Button13, label), cy - 10, Theme.Text2);
        float doneW = ButtonWidth("Done", null, 10);
        var done = new RectF(Layout.LeftInnerRight - doneW, cy - Layout.GhostButtonHeight / 2f, doneW, Layout.GhostButtonHeight);
        Button(done, "Done", null, ButtonKind.Ghost, false);
        Hit(HitKind.DeckTab, done);

        // 13×13 grid.
        for (int row = 0; row < 13; row++)
        {
            for (int column = 0; column < 13; column++)
            {
                var hand = HandClass.FromGrid(row, column);
                var cell = Layout.RangeCell(row, column);
                Hit(HitKind.RangeCell, cell, hand.Index);
                bool on = range.Contains(hand);
                var fill = on ? Theme.Opp : row == column ? Theme.Surface3 : Theme.Surface2;
                RRect(cell, Layout.RangeCellRadius, fill);
                if (vm.HoverRangeCell == hand.Index)
                {
                    Ring(cell, Layout.RangeCellRadius, 1, Theme.Text2);
                }

                Text(on ? Theme.RangeCellOn : Theme.RangeCell, hand.Name, cell.CentreX, cell.Y, on ? Theme.Bg : Theme.Text3,
                    Align.Centre, Layout.RangeCellHeight);
            }
        }

        // Side column (.rside, gap 6).
        float x = Layout.RangeSideX;
        float w = Layout.RangeSideWidth;
        float y = Layout.RangeGridY;
        Text(Theme.RangeCount, $"{range.Combos.ToString(System.Globalization.CultureInfo.InvariantCulture)} combos · {PercentFormat.Value(range.Percent)}%",
            x, y, Theme.Text);
        y += Theme.RangeCount.LineHeight + 6;

        const string note = "Tap hands to add or remove. Pairs on the diagonal, suited above, offsuit below. Used for every random opponent.";
        foreach (string line in Wrap(Theme.RangeNote, note, w))
        {
            Text(Theme.RangeNote, line, x, y, Theme.Text3);
            y += Theme.RangeNote.LineHeight;
        }

        y += 6;

        // Odds | Feel switch (the Deck | Opponent range tabs' look): two segments inset 2 px, the active one in
        // surface-3. Always clickable: it only changes how the presets are built.
        const float switchH = 26;
        Bordered(new RectF(x, y, w, switchH), 6, Theme.Surface2, Theme.Border);
        float segW = (w - 4) / 2f;
        for (int k = 0; k < ViewModel.PresetStyleNames.Length; k++)
        {
            var seg = new RectF(x + 2 + k * segW, y + 2, segW, switchH - 4);
            bool active = (int)vm.PresetStyle == k;
            if (active)
            {
                RRect(seg, 4, Theme.Surface3);
            }

            Text(Theme.Caption11, ViewModel.PresetStyleNames[k], seg.CentreX, y + 6, active ? Theme.Text : Theme.Text3, Align.Centre);
            Hit(HitKind.PresetStyle, seg, k);
        }

        y += switchH + 4;
        Text(Theme.RangeNote, vm.PresetStyleCaption, x, y, Theme.Text3);
        y += Theme.RangeNote.LineHeight + 6;

        const float buttonH = 26, gap = 4;
        float buttonW = (w - gap) / 2f;
        int preset = vm.RangePresetIndex;
        for (int i = 0; i < ViewModel.RangePresetLabels.Length; i++)
        {
            var r = new RectF(x + (i % 2) * (buttonW + gap), y + (i / 2) * (buttonH + gap), buttonW, buttonH);
            bool on = preset == i;
            Bordered(r, 6, on ? Theme.Opp.WithAlpha(Theme.PillOnAlpha) : Theme.Surface2, on ? Theme.Opp : Theme.Border);
            Text(Theme.Caption11, ViewModel.RangePresetLabels[i], r.X + 9, r.CentreY - 7, on ? Theme.Text : Theme.Text2);
            Text(Theme.RangePresetPercent, ViewModel.RangePresetPercents[i].ToString(System.Globalization.CultureInfo.InvariantCulture) + "%",
                r.Right - 9, r.CentreY - 7, Theme.Text3, Align.Right);
            if (!vm.HeadsUp)
            {
                Hit(HitKind.RangePreset, r, i);
            }
        }

        y += 2 * buttonH + gap + 6 + 2;

        // Bluff note: "Bluffing 25%: each opponent gets …", the share in amber.
        string bluff = vm.BluffPercent.ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
        const string lead = "Bluffing ";
        bool first = true;
        foreach (string line in Wrap(Theme.RangeNote, $"{lead}{bluff}: each opponent gets any two cards that often, this range otherwise.", w))
        {
            if (first && line.StartsWith(lead + bluff, StringComparison.Ordinal))
            {
                Text(Theme.RangeNote, lead, x, y, Theme.Text3);
                float bx = x + Measure(Theme.RangeNote, lead);
                Text(Theme.RangeNoteBold, bluff, bx, y, Theme.Tie);
                Text(Theme.RangeNote, line[(lead.Length + bluff.Length)..], bx + Measure(Theme.RangeNoteBold, bluff), y, Theme.Text3);
            }
            else
            {
                Text(Theme.RangeNote, line, x, y, Theme.Text3);
            }

            first = false;
            y += Theme.RangeNote.LineHeight;
        }
    }

    public static Rgba UsedGlyphColour(Suit suit) => suit switch
    {
        Suit.Spades => Theme.UsedSpade,
        Suit.Hearts => Theme.UsedHeart,
        Suit.Diamonds => Theme.UsedDiamond,
        _ => Theme.UsedClub,
    };

    /// <summary>Rank as printed on cards: "10" for ten.</summary>
    public static string RankLabel(Card card) => card.Rank == 10 ? "10" : card.ToString()[..1];

    // =====================================================================================================
    // odds panel
    // =====================================================================================================

    private sealed record Column(string Name, Rgba Colour, CategoryDistribution? Data);

    private void OddsPanel(ViewModel vm)
    {
        Panel(Layout.OddsPanel);
        float x = Layout.OddsInnerX;
        float right = Layout.OddsInnerRight;

        // Head: "ODDS" caps, mode and stage caption (baselines aligned).
        var (bold, rest) = vm.ModeChip();
        string caption = $"{bold} {rest} · {vm.StageText()}";
        Text(Theme.Caption12, caption, right, Layout.OddsTop, Theme.Text3, Align.Right);
        var captionFont = _fonts[Theme.Caption12.Family].At(Theme.Caption12.Size);
        var capsFont = _fonts[Theme.Caps.Family].At(Theme.Caps.Size);
        float baseline = TextLayout.Baseline(Layout.OddsTop, Layout.OddsHeadHeight, captionFont, Theme.Caption12.Size);
        Text(Theme.Caps, "Odds", x, TextLayout.LineTopForBaseline(baseline, 16, capsFont, Theme.Caps.Size), Theme.Text3);

        var columns = Columns(vm);
        float rowH = Layout.CategoryRowHeight(vm.KnownOn, vm.WithPartner);
        string? gate = vm.Gate();
        if (gate is not null || vm.Odds is null && vm.RunState == RunState.Blocked)
        {
            Blocked(gate ?? "Waiting for cards", columns, rowH);
            return;
        }

        var odds = vm.Odds;
        bool exactComplete = vm.IsExactComplete;
        // A part-done exact enumeration walks the deals in order, so its tally is not an estimate: it is shown
        // dimmed, with the progress in place of the ± margin. In a dual run this is the headline (vs-range) half,
        // whose own DealCount the nested snapshot keeps (the top level holds the larger of the two).
        string? progress = vm.IsEnumerating ? PercentFormat.Progress(odds!.Hands, vm.HeadlineOdds!.DealCount) : null;
        bool noOutcome = !vm.KnownOn && vm.Opponents == 0;

        // Dual run: the "vs any two cards" figure beside each headline (design notes, "True odds and realistic odds").
        var any = vm.AnyTwoOdds;
        Alt? Dual(OutcomeStats? stats) => any is null ? null : new Alt(stats, AltMargin(any));
        float y = Layout.FirstBlockY;
        if (vm.IsPartnerMode)
        {
            // Partner mode: the team block shows both numbers (the ticket); the two small blocks keep one line.
            y = EquityBlock(vm, y, "Team", Theme.You, null, odds?.Team, null, big: true, exactComplete, progress, noOutcome,
                Dual(any?.Team));
            y = EquityBlock(vm, y, "You", Theme.You, vm.YouCards, odds?.Player.Outcome, vm.MadeHandLine(0), big: false,
                exactComplete, progress, noOutcome, null);
            y = EquityBlock(vm, y, "Partner", Theme.Partner, vm.KnownCards, odds?.SecondHand?.Outcome, vm.MadeHandLine(1),
                big: false, exactComplete, progress, noOutcome, null);
        }
        else
        {
            y = EquityBlock(vm, y, "You", Theme.You, vm.YouCards, odds?.Player.Outcome, vm.MadeHandLine(0), big: true,
                exactComplete, progress, noOutcome, Dual(any?.Player.Outcome));
            if (vm.KnownOn)
            {
                y = EquityBlock(vm, y, "Known hand", Theme.Known, vm.KnownCards, odds?.SecondHand?.Outcome, vm.MadeHandLine(1),
                    big: true, exactComplete, progress, noOutcome, null);
            }
        }

        float tableTop = y + Layout.TableGap;
        if (vm.IsDual)
        {
            // The caption lines make the blocks taller: shrink the table rows (never drop a number, style guide
            // rule 12) so the table still ends above the footer.
            float fit = MathF.Floor((Layout.FooterTop - tableTop - Layout.TableHeaderHeight - 1 - Layout.MostLikelyRowHeight) / 9f) - 1;
            rowH = MathF.Min(rowH, fit);
        }

        float tableBottom = CategoryTable(tableTop, columns, rowH);
        Footer(vm, MathF.Max(Layout.FooterTop, tableBottom));
    }

    /// <summary>The "vs any two cards" figure of a dual block and its margin text.</summary>
    private sealed record Alt(OutcomeStats? Stats, string? Progress);

    /// <summary>Progress in place of the alt's margin while its own exact enumeration is part-done, else null.</summary>
    private static string? AltMargin(OddsSnapshot any) =>
        any is { IsExact: true, IsComplete: false } ? PercentFormat.Progress(any.Hands, any.DealCount) : null;

    private static List<Column> Columns(ViewModel vm)
    {
        var odds = vm.Odds;
        var columns = new List<Column> { new("You", Theme.You, odds?.Player.Categories) };
        if (vm.KnownOn)
        {
            columns.Add(new Column(vm.WithPartner ? "Partner" : "Known", vm.WithPartner ? Theme.Partner : Theme.Known,
                odds?.SecondHand?.Categories));
        }

        if ((!vm.KnownOn || vm.WithPartner) && vm.Opponents > 0)
        {
            // With a range the column is the range result ("OPP. RANGE"), otherwise the average random opponent.
            columns.Add(new Column(vm.UsesRange ? "Opp. range" : "Avg opp.", Theme.Opp, odds?.Opponents));
        }

        return columns;
    }

    /// <summary>
    /// Draws one equity block from <paramref name="y"/> and returns the next block's top. A non-null
    /// <paramref name="progress"/> marks a part-done exact enumeration: the figures are dimmed and the progress
    /// takes the margin's place. A non-null <paramref name="alt"/> is a dual block (index.html eqBlock with .alt):
    /// "vs their range + N% bluffs" over the headline, and "vs any two cards" with its own margin left of a divider.
    /// </summary>
    private float EquityBlock(ViewModel vm, float y, string name, Rgba colour, Card[]? cards, OutcomeStats? stats,
        (string Label, string Text)? made, bool big, bool exactComplete, string? progress, bool noOutcome, Alt? alt)
    {
        bool enumerating = progress is not null;
        float topH = big ? Layout.HeadlineLine : Layout.SecondaryLine;
        float capH = alt is null ? 0 : Layout.DualCaptionLine;
        float tail = noOutcome ? 6 + 20 : Layout.BarGap + Layout.BarHeight + Layout.LegendGap + Layout.LegendLine;
        float h = Layout.BlockPadTop + capH + topH + (made is null ? 0 : Layout.MadeLineGap + Layout.MadeLine) + tail + Layout.BlockPadBottom;
        var block = new RectF(Layout.OddsInnerX, y, Layout.OddsInnerWidth, h);
        RRect(block, Layout.BlockRadius, colour);
        RRect(new RectF(block.X + Layout.BlockRule, block.Y, block.W - Layout.BlockRule, block.H), Layout.BlockRadius - 2,
            Theme.Surface2);

        float cx = Layout.BlockContentX;
        float top = y + Layout.BlockPadTop;

        // The name row is centred on the whole top group (caption + value when dual).
        float cy = top + (capH + topH) / 2f;
        Text(Theme.EqName, name, cx, cy - 10, colour);
        float mx = cx + Measure(Theme.EqName, name) + 8;
        if (cards is not null)
        {
            int count = cards.Length == 0 ? 2 : cards.Length;
            for (int i = 0; i < count; i++)
            {
                string key = cards.Length == 0 ? CardAtlas.MiniUnknown : CardAtlas.Mini(cards[i]);
                Sprite(key, new RectF(mx, cy - 10, 26, 20), Theme.White);
                mx += 26 + (i < count - 1 ? 3 : 0);
            }

            mx += 8;
        }

        string value = stats is null ? "—" : PercentFormat.Value(stats.EquityPercent) + "%";
        string margin = stats is null ? "" : progress ?? PercentFormat.Margin(stats.EquityMarginPercent, exactComplete);
        var valueColour = enumerating ? Theme.Text3 : Theme.Text;
        var valueStyle = big ? Theme.Headline : Theme.Secondary;
        var valueFont = _fonts[valueStyle.Family].At(valueStyle.Size);
        var marginFont = _fonts[Theme.Margin.Family].At(Theme.Margin.Size);
        float valueTop = top + capH;
        float baseline = TextLayout.Baseline(valueTop, topH, valueFont, valueStyle.Size);
        float marginTop = TextLayout.LineTopForBaseline(baseline, Theme.Margin.LineHeight, marginFont, Theme.Margin.Size);
        float marginW = Measure(Theme.Margin, margin);
        if (big || alt is not null)
        {
            float valueRight = Layout.HeadlineRight - (margin.Length > 0 ? 4 + marginW : 0);
            Text(valueStyle, value, valueRight, valueTop, valueColour, Align.Right, topH);
            Text(Theme.Margin, margin, Layout.HeadlineRight, marginTop, Theme.Text3, Align.Right);
        }
        else
        {
            Text(valueStyle, value, mx, valueTop, valueColour, Align.Left, topH);
            Text(Theme.Margin, margin, mx + Measure(valueStyle, value) + 4, marginTop, Theme.Text3);
        }

        if (alt is not null)
        {
            // Headline caption, right-aligned over the headline group.
            string caption = vm.RangeHeadlineCaption;
            Text(Theme.AltCaption, caption, Layout.HeadlineRight, top, Theme.Text3, Align.Right);
            float groupW = MathF.Max(Measure(Theme.AltCaption, caption),
                Measure(valueStyle, value) + (margin.Length > 0 ? 4 + marginW : 0));
            float groupLeft = Layout.HeadlineRight - groupW;

            // .alt: caption + Mono 20 value, its own margin; padding-right 14, 1 px border-right, margin-right 2,
            // then the headline group's margin-left 14. Centred on the top group like the name row.
            float dividerX = groupLeft - Layout.DualGroupGap - Layout.AltMarginRight - 1;
            float altH = Layout.DualCaptionLine + Layout.AltValueLine;
            float altTop = top + (capH + topH - altH) / 2f;
            Rect(new RectF(dividerX, altTop, 1, altH), Theme.BorderStrong);
            float altRight = dividerX - Layout.AltPadRight;
            Text(Theme.AltCaption, "vs any two cards", altRight, altTop, Theme.Text3, Align.Right);

            var altStats = alt.Stats;
            string altValue = altStats is null ? "—" : PercentFormat.Value(altStats.EquityPercent) + "%";
            bool altExactComplete = vm.AnyTwoOdds is { IsExact: true, IsComplete: true };
            string altMargin = altStats is null ? "" : alt.Progress ?? PercentFormat.Margin(altStats.EquityMarginPercent, altExactComplete);
            float altValueTop = altTop + Layout.DualCaptionLine;
            var altFont = _fonts[Theme.AltValue.Family].At(Theme.AltValue.Size);
            var legendFont = _fonts[Theme.Legend.Family].At(Theme.Legend.Size);
            float altBaseline = TextLayout.Baseline(altValueTop, Layout.AltValueLine, altFont, Theme.AltValue.Size);
            float altMarginTop = TextLayout.LineTopForBaseline(altBaseline, Theme.Legend.LineHeight, legendFont, Theme.Legend.Size);
            float altMarginW = Measure(Theme.Legend, altMargin);
            Text(Theme.AltValue, altValue, altRight - (altMargin.Length > 0 ? 4 + altMarginW : 0), altValueTop,
                alt.Progress is null ? Theme.Text2 : Theme.Text3, Align.Right, Layout.AltValueLine);
            Text(Theme.Legend, altMargin, altRight, altMarginTop, Theme.Text3, Align.Right);
        }

        float ly = valueTop + topH;
        if (made is { } line)
        {
            string label = line.Label + ": ";
            Text(Theme.Made, label, cx, ly + Layout.MadeLineGap, Theme.Text2);
            Text(Theme.MadeBold, line.Text, cx + Measure(Theme.Made, label), ly + Layout.MadeLineGap, Theme.Text);
            ly += Layout.MadeLineGap + Layout.MadeLine;
        }

        float contentW = Layout.HeadlineRight - cx;
        if (noOutcome)
        {
            Text(Theme.Body13, "No opponents: hand odds only, no win/lose.", cx, ly + 6, Theme.Text3);
        }
        else
        {
            float by = ly + Layout.BarGap;
            var bar = new RectF(cx, by, contentW, Layout.BarHeight);
            RRect(bar, 4, Theme.Lose);
            if (stats is not null)
            {
                float winW = (float)(contentW * stats.WinPercent / 100.0);
                float tieW = (float)(contentW * stats.TiePercent / 100.0);
                if (winW > 0)
                {
                    RRect(new RectF(cx, by, winW, Layout.BarHeight), MathF.Min(4, winW / 2f), Theme.Win);
                    if (winW > 8)
                    {
                        Rect(new RectF(cx + winW - 4, by, 4, Layout.BarHeight), Theme.Win);
                    }
                }

                if (tieW > 0)
                {
                    Rect(new RectF(cx + winW, by, tieW, Layout.BarHeight), Theme.Tie);
                }
            }

            float legendY = by + Layout.BarHeight + Layout.LegendGap;
            float lx = cx;
            (string Label, Rgba Colour, double? Value)[] items =
            [
                ("Win", Theme.Win, stats?.WinPercent),
                ("Tie", Theme.Tie, stats?.TiePercent),
                ("Lose", Theme.Lose, stats?.LosePercent),
            ];
            foreach (var (label, swatch, v) in items)
            {
                RRect(new RectF(lx, legendY + 4, 8, 8), 2, swatch);
                string text = $"{label} {(v is double d ? PercentFormat.Value(d) : "—")}%";
                Text(Theme.Legend, text, lx + 14, legendY, enumerating ? Theme.Text3 : Theme.Text2);
                lx += 14 + Measure(Theme.Legend, text) + 14;
            }

            // With a range the bar, legend and table follow the range result.
            Text(Theme.LegendLabel, vm.IsDual ? "bar: vs their range" : "equity", Layout.HeadlineRight, legendY, Theme.Text3, Align.Right);
        }

        return y + h + Layout.BlockGap;
    }

    /// <summary>The 9-row hand-category table plus "Most likely"; returns its bottom.</summary>
    private float CategoryTable(float top, List<Column> columns, float rowH)
    {
        // Column widths as a CSS auto table: max-content widths, spare space shared in proportion.
        var maxContent = new List<float>();
        float nameW = Measure(Theme.TableHead, "By the river");
        foreach (string n in ViewModel.CategoryNames)
        {
            nameW = MathF.Max(nameW, Measure(Theme.CellName, n));
        }

        nameW = MathF.Max(nameW, Measure(Theme.LikelyValue, "Most likely"));
        maxContent.Add(nameW + Layout.CellPadX);
        foreach (var c in columns)
        {
            float w = 8 + 6 + Measure(Theme.TableHead, c.Name);
            if (c.Data is not null)
            {
                foreach (double v in c.Data.Percent)
                {
                    w = MathF.Max(w, Measure(Theme.CellValueTop, PercentFormat.Cell(v)));
                }

                w = MathF.Max(w, Measure(Theme.LikelyValue, LikelyName(c.Data)));
            }

            maxContent.Add(w + 2 * Layout.CellPadX);
        }

        var widths = Layout.CategoryColumns(maxContent);
        var xs = new float[widths.Length];
        xs[0] = Layout.OddsInnerX;
        for (int i = 1; i < xs.Length; i++)
        {
            xs[i] = xs[i - 1] + widths[i - 1];
        }

        float tableW = Layout.OddsInnerWidth;

        // Header.
        Text(Theme.TableHead, "By the river", xs[0], top + 4, Theme.Text3);
        for (int j = 0; j < columns.Count; j++)
        {
            float cr = xs[j + 1] + widths[j + 1] - Layout.CellPadX;
            float tw = Measure(Theme.TableHead, columns[j].Name);
            Text(Theme.TableHead, columns[j].Name, cr, top + 4, Theme.Text3, Align.Right);
            RRect(new RectF(cr - tw - 6 - 8, top + 8, 8, 8), 2, columns[j].Colour);
        }

        float ry = top + Layout.TableHeaderHeight;
        for (int r = 0; r < ViewModel.CategoryNames.Length; r++)
        {
            Rect(new RectF(xs[0], ry, tableW, 1), Theme.RowLine);
            float cellTop = ry + 1;
            Text(Theme.CellName, ViewModel.CategoryNames[r], xs[0], cellTop, Theme.Text2, Align.Left, rowH);
            for (int j = 0; j < columns.Count; j++)
            {
                var col = columns[j];
                float colX = xs[j + 1];
                float colW = widths[j + 1];
                float cr = colX + colW - Layout.CellPadX;
                if (col.Data is null)
                {
                    Text(Theme.CellValue, "—", cr, cellTop, Theme.Text3, Align.Right, rowH);
                    continue;
                }

                double v = col.Data.Percent[r];
                bool isTop = col.Data.MostLikely.Contains((HandCategory)r);
                if (isTop)
                {
                    RRect(new RectF(colX, cellTop + 2, colW, rowH - 4), 6, col.Colour.WithAlpha(Theme.MostLikelyPillAlpha));
                }

                if (v > 0)
                {
                    float bw = MathF.Max(2, (float)((colW - 2 * Layout.CellPadX) * v / 100.0));
                    Rect(new RectF(colX + Layout.CellPadX, cellTop + rowH - 6, bw, 3), col.Colour.WithAlpha(Theme.CategoryBarAlpha));
                }

                var colour = isTop ? col.Colour : v == 0 ? Theme.Text3 : Theme.Text;
                Text(isTop ? Theme.CellValueTop : Theme.CellValue, PercentFormat.Cell(v), cr, cellTop, colour, Align.Right, rowH);
            }

            ry += rowH + 1;
        }

        // "Most likely" row.
        Rect(new RectF(xs[0], ry, tableW, 1), Theme.BorderStrong);
        float likelyTop = ry + 1 + (Layout.MostLikelyRowHeight - 26) / 2f;
        Text(Theme.LikelyValue, "Most likely", xs[0], likelyTop, Theme.Text3, Align.Left, 26);
        for (int j = 0; j < columns.Count; j++)
        {
            var col = columns[j];
            float cr = xs[j + 1] + widths[j + 1] - Layout.CellPadX;
            if (col.Data is null)
            {
                Text(Theme.LikelyValue, "—", cr, likelyTop, Theme.Text, Align.Right, 26);
            }
            else
            {
                Text(Theme.LikelyValue, LikelyName(col.Data), cr, likelyTop, col.Colour, Align.Right, 26);
            }
        }

        return ry + 1 + Layout.MostLikelyRowHeight;
    }

    private static string LikelyName(CategoryDistribution data) =>
        data.MostLikely.Count > 0 ? ViewModel.CategoryNames[(int)data.MostLikely[0]] : "—";

    private void Footer(ViewModel vm, float top)
    {
        Rect(new RectF(Layout.OddsInnerX, top, Layout.OddsInnerWidth, 1), Theme.Border);
        float ky = top + 1 + 10;
        float vy = ky + 14;

        // While enumerating, "hands / deals" can overrun its cell into Elapsed (73,728 / 1,712,304): then show just
        // the count, since the headline already shows the progress %. Measured through every bake (the widest the
        // window can draw it): at the 14 px bake alone that string is 144 px and passes, but 151–156 px elsewhere.
        string hands = vm.FooterHandsValue;
        if (vm.IsEnumerating && TextLayout.MeasureWidest(_fonts, Theme.FooterValue, hands) > Layout.FooterColumnWidth)
        {
            hands = vm.FooterHandsCount;
        }

        (string Key, string Value, TextStyle Style)[] cells =
        [
            (vm.FooterHandsLabel, hands, Theme.FooterValue),
            (vm.FooterSpeedLabel, vm.FooterSpeedValue, Theme.FooterValue),
            ("Method · margin is 95%", vm.FooterMethodValue, Theme.FooterMethod),
        ];
        for (int i = 0; i < cells.Length; i++)
        {
            float x = Layout.FooterColumnX(i);
            Text(Theme.FooterKey, cells[i].Key, x, ky, Theme.Text3);
            Text(cells[i].Style, cells[i].Value, x, vy, Theme.Text);
        }
    }

    /// <summary>Blocked results: ghost spade, the gate sentence, two hints, and the table at 35% with dashes.</summary>
    private void Blocked(string sentence, List<Column> columns, float rowH)
    {
        var ghost = columns.Select(c => c with { Data = null }).ToList();
        float tableH = Layout.TableHeaderHeight + 9 * (rowH + 1) + 1 + Layout.MostLikelyRowHeight;
        float tableTop = Layout.OddsInnerBottom - tableH;
        float areaTop = Layout.FirstBlockY;
        float areaBottom = tableTop - 4;
        const float contentH = 40 + 10 + 28 + 10 + 20 + 10 + 20;
        float y = areaTop + (areaBottom - areaTop - contentH) / 2f;
        float cx = Layout.OddsInnerX + Layout.OddsInnerWidth / 2f;

        Sprite(CardAtlas.SuitMaskKey(Suit.Spades, 40), new RectF(cx - 20, y, 40, 40), Theme.BorderStrong);
        y += 50;
        Text(Theme.EmptyBig, sentence, cx, y, Theme.Text, Align.Centre);
        y += 38;
        const string hint = "Click a card in the deck, or just start typing: ";
        const string example = "As Kd";
        float hintW = Measure(Theme.Hint, hint) + Measure(Theme.HintMono, example);
        Text(Theme.Hint, hint, cx - hintW / 2f, y, Theme.Text3);
        Text(Theme.HintMono, example, cx - hintW / 2f + Measure(Theme.Hint, hint), y, Theme.Text2);
        y += 30;
        Text(Theme.Hint, "Odds start by themselves once the hands are set.", cx, y, Theme.Text3, Align.Centre);

        WithOpacity(Theme.GhostTableAlpha, () => CategoryTable(tableTop, ghost, rowH));
    }

    // =====================================================================================================
    // primitives
    // =====================================================================================================

    private enum ButtonKind
    {
        Default,
        Primary,
        Ghost,
    }

    private float KbdWidth(string text) => Measure(Theme.Kbd, text) + 8 + 2;

    private float ButtonWidth(string label, string? kbd, float padX) =>
        1 + padX + Measure(Theme.Button13, label) + (kbd is null ? 0 : 8 + KbdWidth(kbd)) + padX + 1;

    private void Button(RectF r, string label, string? kbd, ButtonKind kind, bool disabled)
    {
        WithOpacity(disabled ? Theme.DisabledAlpha : 1f, () =>
        {
            switch (kind)
            {
                case ButtonKind.Primary:
                    Bordered(r, 8, Theme.You, Theme.You);
                    break;
                case ButtonKind.Default:
                    Bordered(r, 8, Theme.Surface2, Theme.BorderStrong);
                    break;
            }

            float padX = kind == ButtonKind.Ghost ? 10 : 14;
            var textColour = kind switch
            {
                ButtonKind.Primary => Theme.White,
                ButtonKind.Ghost => Theme.Text2,
                _ => Theme.Text,
            };
            float x = r.X + 1 + padX;
            Text(Theme.Button13, label, x, r.CentreY - 10, textColour);
            if (kbd is not null)
            {
                float kx = x + Measure(Theme.Button13, label) + 8;
                var chip = new RectF(kx, r.CentreY - 9, KbdWidth(kbd), 18);
                Ring(chip, 4, 1, kind == ButtonKind.Primary ? Theme.White.WithAlpha(0.4f) : Theme.BorderStrong);
                Text(Theme.Kbd, kbd, chip.X + 5, chip.Y + 1, kind == ButtonKind.Primary ? Theme.White : Theme.Text3);
            }
        });
    }

    private void Panel(RectF r) => Bordered(r, Layout.PanelRadius, Theme.Surface, Theme.Border);

    /// <summary>A fill inset by the 1 px border, and the border as a ring (no overlap, so translucent colours stay right).</summary>
    private void Bordered(RectF r, float radius, Rgba fill, Rgba border)
    {
        RRect(r.Inflate(-1), MathF.Max(0, radius - 1), fill);
        Ring(r, radius, 1, border);
    }

    private void WithOpacity(float opacity, Action draw)
    {
        float saved = _opacity;
        _opacity *= opacity;
        try
        {
            draw();
        }
        finally
        {
            _opacity = saved;
        }
    }

    private void Rect(RectF r, Rgba c) => _ops.Add(new RectOp(r, c.Fade(_opacity), Layer));

    private void RRect(RectF r, float radius, Rgba c) => _ops.Add(new RoundedRectOp(r, radius, c.Fade(_opacity), Layer));

    private void Ring(RectF r, float radius, float thickness, Rgba c) =>
        _ops.Add(new OutlineOp(r, radius, thickness, c.Fade(_opacity), Layer));

    private void Circle(float cx, float cy, float radius, Rgba c) =>
        RRect(new RectF(cx - radius, cy - radius, 2 * radius, 2 * radius), radius, c);

    private void Sprite(string key, RectF r, Rgba tint) => _ops.Add(new SpriteOp(key, r, tint.Fade(_opacity), Layer));

    private void Text(TextStyle style, string text, float x, float y, Rgba colour, Align align = Align.Left,
        float? lineHeight = null)
    {
        if (text.Length == 0)
        {
            return;
        }

        _ops.Add(new TextOp(style, text, x, y, lineHeight ?? style.LineHeight, colour.Fade(_opacity), align, Layer));
    }

    private float Measure(TextStyle style, string text) => TextLayout.Measure(_fonts, style, text);

    private IEnumerable<string> Wrap(TextStyle style, string text, float width)
    {
        var line = "";
        foreach (string word in text.Split(' '))
        {
            string candidate = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && Measure(style, candidate) > width)
            {
                yield return line;
                line = word;
            }
            else
            {
                line = candidate;
            }
        }

        if (line.Length > 0)
        {
            yield return line;
        }
    }
}
