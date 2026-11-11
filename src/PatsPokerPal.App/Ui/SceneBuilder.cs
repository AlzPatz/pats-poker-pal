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

        // You.
        GroupLabel(Layout.LeftInnerX, "You", Theme.You);
        Slot(vm, ViewModel.You1, off: false);
        Slot(vm, ViewModel.You2, off: false);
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
            Slot(vm, ViewModel.Known1, off: false);
            Slot(vm, ViewModel.Known2, off: false);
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
            Slot(vm, i, off: false);
        }

        // Clear buttons and the warn line.
        float clearCardW = ButtonWidth("Clear card", "Bksp", 10);
        var clearCard = new RectF(Layout.LeftInnerRight - clearCardW, Layout.ClearCardY, clearCardW, Layout.GhostButtonHeight);
        Button(clearCard, "Clear card", "Bksp", ButtonKind.Ghost, false);
        Hit(HitKind.ClearCard, clearCard);
        float clearAllW = ButtonWidth("Clear all", "Shift Bksp", 10);
        var clearAll = new RectF(Layout.LeftInnerRight - clearAllW, Layout.ClearAllY, clearAllW, Layout.GhostButtonHeight);
        Button(clearAll, "Clear all", "Shift Bksp", ButtonKind.Ghost, false);
        Hit(HitKind.ClearAll, clearAll);

        string? gate = vm.Gate();
        if (gate is not null && vm.AnyCard)
        {
            var warn = Layout.WarnLine;
            Bordered(warn, 8, Theme.Warn.WithAlpha(Theme.WarnFillAlpha), Theme.Warn.WithAlpha(Theme.WarnBorderAlpha));
            Text(Theme.Body13Line16, "▲ " + gate, warn.X + 13, warn.CentreY - 8, Theme.Warn);
        }
    }

    private void RangeStrip(ViewModel vm)
    {
        float y = Layout.RangeBarY;
        float cy = y + Layout.RangeBarHeight / 2f;
        WithOpacity(vm.HeadsUp ? Theme.DisabledAlpha : 1f, () =>
        {
            string cap = vm.HeadsUp ? "Range: off in heads-up" : "They play";
            float capW = vm.HeadsUp ? 150 : 70;
            Text(Theme.Caps, cap, Layout.LeftInnerX, cy - 8, Theme.Text3);

            // Preset pills, "Any two" on (hand ranges are a later ticket; drawn as the mock's default state).
            float x = Layout.LeftInnerX + capW + 10;
            (string Bold, string Tail, bool On)[] pills =
            [
                ("Any two", "", true),
                ("Loose", " 40%", false),
                ("Standard", " 25%", false),
                ("Tight", " 10%", false),
                ("Edit", " ▶", false),
            ];
            foreach (var (bold, rest, on) in pills)
            {
                float bw = Measure(Theme.Medium12, bold);
                var restStyle = rest == " ▶" ? Theme.Caption11 : Theme.Medium12;
                float w = 1 + 10 + bw + Measure(restStyle, rest) + 10 + 1;
                var r = new RectF(x, cy - 15, w, 30);
                Bordered(r, 8, on ? Theme.Opp.WithAlpha(Theme.PillOnAlpha) : Theme.Surface2, on ? Theme.Opp : Theme.Border);
                Text(Theme.Medium12, bold, x + 11, cy - 8, Theme.Text);
                if (rest.Length > 0)
                {
                    Text(restStyle, rest, x + 11 + bw, cy - 8, on ? Theme.Text : Theme.Text2);
                }

                x += w + 4;
            }

            // Bluffing slider: disabled under "Any two", at 25%.
            WithOpacity(Theme.DisabledAlpha, () =>
            {
                const float bluff = 25;
                float capBluffW = Measure(Theme.Caps, "Bluffing");
                float total = capBluffW + 10 + 96 + 10 + 34;
                float bx = Layout.LeftInnerRight - total;
                Text(Theme.Caps, "Bluffing", bx, cy - 8, Theme.Text3);
                float sx = bx + capBluffW + 10;
                RRect(new RectF(sx, cy - 2, 96, 4), 2, Theme.BorderStrong);
                RRect(new RectF(sx, cy - 2, 96 * bluff / 100f, 4), 2, Theme.Tie);
                Circle(sx + 96 * bluff / 100f, cy, 10, Theme.Tie.WithAlpha(0.25f));
                Circle(sx + 96 * bluff / 100f, cy, 7, Theme.White);
                Text(Theme.Bluff, "25%", sx + 96 + 10, cy - 10, Theme.Tie);
            });
        });
    }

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

    /// <summary>A card slot with its draw-time states: empty, hover, selected ring, filled, off.</summary>
    private void Slot(ViewModel vm, int index, bool off)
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
                RRect(r.Offset(0, 2), Layout.SlotRadius, Theme.Black.WithAlpha(Theme.DropLineAlpha));
                Sprite(CardAtlas.Slot(card.Value), r, Theme.White);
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

        // Deck | Opponent range tabs, Deck on.
        float deckW = Measure(Theme.Caps, "Deck");
        float rangeW = Measure(Theme.Caps, "Opponent range");
        float tabsW = 1 + 2 + (12 + deckW + 12) + 2 + (12 + rangeW + 12) + 2 + 1;
        Bordered(new RectF(Layout.LeftInnerX, y, tabsW, Layout.DeckHeadHeight), 8, Theme.Surface2, Theme.Border);
        RRect(new RectF(Layout.LeftInnerX + 3, y + 3, 24 + deckW, 30), 6, Theme.Surface3);
        Text(Theme.Caps, "Deck", Layout.LeftInnerX + 15, cy - 8, Theme.Text);
        Text(Theme.Caps, "Opponent range", Layout.LeftInnerX + 3 + 24 + deckW + 2 + 12, cy - 8, Theme.Text3);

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
        // dimmed, with the progress in place of the ± margin.
        string? progress = vm.IsEnumerating ? PercentFormat.Progress(odds!.Hands, odds.DealCount) : null;
        bool noOutcome = !vm.KnownOn && vm.Opponents == 0;
        float y = Layout.FirstBlockY;
        if (vm.IsPartnerMode)
        {
            y = EquityBlock(y, "Team", Theme.You, null, odds?.Team, null, big: true, exactComplete, progress, noOutcome);
            y = EquityBlock(y, "You", Theme.You, vm.YouCards, odds?.Player.Outcome, vm.MadeHandLine(0), big: false,
                exactComplete, progress, noOutcome);
            y = EquityBlock(y, "Partner", Theme.Partner, vm.KnownCards, odds?.SecondHand?.Outcome, vm.MadeHandLine(1),
                big: false, exactComplete, progress, noOutcome);
        }
        else
        {
            y = EquityBlock(y, "You", Theme.You, vm.YouCards, odds?.Player.Outcome, vm.MadeHandLine(0), big: true,
                exactComplete, progress, noOutcome);
            if (vm.KnownOn)
            {
                y = EquityBlock(y, "Known hand", Theme.Known, vm.KnownCards, odds?.SecondHand?.Outcome, vm.MadeHandLine(1),
                    big: true, exactComplete, progress, noOutcome);
            }
        }

        float tableBottom = CategoryTable(y + Layout.TableGap, columns, rowH);
        Footer(vm, MathF.Max(Layout.FooterTop, tableBottom));
    }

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
            columns.Add(new Column("Avg opp.", Theme.Opp, odds?.Opponents));
        }

        return columns;
    }

    /// <summary>
    /// Draws one equity block from <paramref name="y"/> and returns the next block's top. A non-null
    /// <paramref name="progress"/> marks a part-done exact enumeration: the figures are dimmed and the progress
    /// takes the margin's place.
    /// </summary>
    private float EquityBlock(float y, string name, Rgba colour, Card[]? cards, OutcomeStats? stats,
        (string Label, string Text)? made, bool big, bool exactComplete, string? progress, bool noOutcome)
    {
        bool enumerating = progress is not null;
        float topH = big ? Layout.HeadlineLine : Layout.SecondaryLine;
        float tail = noOutcome ? 6 + 20 : Layout.BarGap + Layout.BarHeight + Layout.LegendGap + Layout.LegendLine;
        float h = Layout.BlockPadTop + topH + (made is null ? 0 : Layout.MadeLineGap + Layout.MadeLine) + tail + Layout.BlockPadBottom;
        var block = new RectF(Layout.OddsInnerX, y, Layout.OddsInnerWidth, h);
        RRect(block, Layout.BlockRadius, colour);
        RRect(new RectF(block.X + Layout.BlockRule, block.Y, block.W - Layout.BlockRule, block.H), Layout.BlockRadius - 2,
            Theme.Surface2);

        float cx = Layout.BlockContentX;
        float top = y + Layout.BlockPadTop;
        float cy = top + topH / 2f;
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
        float baseline = TextLayout.Baseline(top, topH, valueFont, valueStyle.Size);
        float marginTop = TextLayout.LineTopForBaseline(baseline, Theme.Margin.LineHeight, marginFont, Theme.Margin.Size);
        float marginW = Measure(Theme.Margin, margin);
        if (big)
        {
            float valueRight = Layout.HeadlineRight - (margin.Length > 0 ? 4 + marginW : 0);
            Text(valueStyle, value, valueRight, top, valueColour, Align.Right, topH);
            Text(Theme.Margin, margin, Layout.HeadlineRight, marginTop, Theme.Text3, Align.Right);
        }
        else
        {
            Text(valueStyle, value, mx, top, valueColour, Align.Left, topH);
            Text(Theme.Margin, margin, mx + Measure(valueStyle, value) + 4, marginTop, Theme.Text3);
        }

        float ly = top + topH;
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

            Text(Theme.LegendLabel, "equity", Layout.HeadlineRight, legendY, Theme.Text3, Align.Right);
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
        (string Key, string Value, TextStyle Style)[] cells =
        [
            (vm.FooterHandsLabel, vm.FooterHandsValue, Theme.FooterValue),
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
