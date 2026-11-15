using System.Globalization;
using PatsPokerPal.Engine;
using Range = PatsPokerPal.Engine.Range;

namespace PatsPokerPal.App.Ui;

/// <summary>What a held left button is doing: painting range cells in or out, or moving the bluff slider.</summary>
public enum PointerDrag
{
    None,
    PaintAdd,
    PaintRemove,
    Slider,
}

/// <summary>The left panel's clear buttons (Card, Board, All), for their hover and held looks; None for none.</summary>
public enum ClearButton
{
    None,
    Card,
    Board,
    All,
}

public enum RunState
{
    Running,
    ExactFinished,
    Blocked,
    Paused,
}

/// <summary>Who holds a card on the table (deck owner dot colour).</summary>
public enum CardOwner
{
    None,
    You,
    Known,
    Partner,
    Board,
}

/// <summary>
/// Everything the renderer draws from: the deal, toggles, opponents, selection/hover, run state and a frozen
/// engine snapshot. The derived helpers port the mock's logic (docs/ui-mock/index.html: gate, stage, modeText,
/// owner) so rendering stays a pure function of this record.
/// </summary>
public sealed record ViewModel
{
    public const int You1 = 0;
    public const int You2 = 1;
    public const int Known1 = 2;
    public const int Known2 = 3;
    public const int Flop1 = 4;
    public const int Flop2 = 5;
    public const int Flop3 = 6;
    public const int Turn = 7;
    public const int River = 8;
    public const int SlotCount = 9;

    public static readonly string[] SlotNames =
        ["You 1", "You 2", "Known 1", "Known 2", "Flop 1", "Flop 2", "Flop 3", "Turn", "River"];

    /// <summary>Table row names, in <see cref="HandCategory"/> order.</summary>
    public static readonly string[] CategoryNames =
        ["Straight flush", "Four of a kind", "Full house", "Flush", "Straight", "Three of a kind", "Two pair", "Pair", "High card"];

    /// <summary>Slot cards in the mock's order: You1, You2, Known1, Known2, Flop1-3, Turn, River.</summary>
    public IReadOnlyList<Card?> Slots { get; init; } = new Card?[SlotCount];

    public bool KnownOn { get; init; }

    /// <summary>The known hand plays with you (partner mode) rather than against you.</summary>
    public bool WithPartner { get; init; }

    /// <summary>Random opponents, 0..9 (shown as 0 in heads-up).</summary>
    public int Opponents { get; init; }

    /// <summary>The selected slot (the "next card" ring), or −1.</summary>
    public int SelectedSlot { get; init; } = -1;

    /// <summary>The slot under the pointer, or −1 (draw-time state only).</summary>
    public int HoverSlot { get; init; } = -1;

    /// <summary>The deck card under the pointer (draw-time state only).</summary>
    public Card? HoverDeckCard { get; init; }

    public RunState RunState { get; init; }

    public OddsSnapshot? Odds { get; init; }

    // ---- typed card entry (InputController) ----

    /// <summary>The partly typed card, e.g. "1", "10" or "K" (upper-cased); empty when nothing is pending.</summary>
    public string TypedBuffer { get; init; } = "";

    /// <summary>The inline message for a rejected typed card ("K♦ is already in use"), or null.</summary>
    public string? EntryError { get; init; }

    /// <summary>When <see cref="EntryError"/> stops showing, in fixed-step seconds (ticks / 60).</summary>
    public double EntryErrorUntil { get; init; }

    /// <summary>
    /// A typed card was just placed, so the next Space is the separator of "As Kd" rather than Run/Stop.
    /// </summary>
    public bool EntrySeparatorPending { get; init; }

    // ---- opponent range (design notes, "True odds and realistic odds") ----

    /// <summary>The range every random opponent plays; <see cref="Range.AnyTwo"/> is the single-number view.</summary>
    public Range OpponentRange { get; init; } = Range.AnyTwo;

    /// <summary>The Bluffing slider, 0..100 in steps of 5 (the mock's default is 25).</summary>
    public int BluffPercent { get; init; } = 25;

    /// <summary>The Deck panel shows the Opponent range tab instead of the deck.</summary>
    public bool RangeTabOpen { get; init; }

    /// <summary>The range grid cell under the pointer (<c>HandClass.Index</c>), or −1 (draw-time state only).</summary>
    public int HoverRangeCell { get; init; } = -1;

    /// <summary>What the held left button is doing (set by a click, cleared on release).</summary>
    public PointerDrag Drag { get; init; }

    /// <summary>The enabled clear button under the pointer, or None (draw-time state only: its look and the dim preview).</summary>
    public ClearButton HoverClear { get; init; }

    /// <summary>The clear button the left button went down on (set by a click, cleared on release; draw-time state only).</summary>
    public ClearButton PressedClear { get; init; }

    /// <summary>How the presets are built (the editor's Odds | Feel switch); Odds is the default.</summary>
    public PresetStyle PresetStyle { get; init; } = PresetStyle.Odds;

    /// <summary>Short pill labels for <see cref="Range.PresetNames"/>, in the same order.</summary>
    public static readonly string[] RangePresetLabels = ["Any two", "Loose", "Standard", "Tight"];

    /// <summary>The nominal share of each preset, for the pills and preset buttons ("40%").</summary>
    public static readonly int[] RangePresetPercents = [100, 40, 25, 10];

    /// <summary>The switch's segment texts, in <see cref="Engine.PresetStyle"/> order (Odds, Feel).</summary>
    public static readonly string[] PresetStyleNames = ["Odds", "Feel"];

    /// <summary>The dim tag after the lit Loose/Standard/Tight pill while Feel is on.</summary>
    public const string FeelTag = " · feel";

    // ---- derived ----

    /// <summary>
    /// Everything the engine run depends on (the nine slots, the known-hand switch, partner mode, opponents and, when
    /// a range is in effect, the range and bluff share): the engine host restarts the run whenever this changes.
    /// The tab, hover and drag state are not in it, so they never restart the run.
    /// </summary>
    public string DealKey
    {
        get
        {
            var parts = new string[SlotCount + 3];
            for (int i = 0; i < SlotCount; i++)
            {
                parts[i] = Slots[i]?.ToString() ?? "-";
            }

            parts[SlotCount] = KnownOn ? "K" : "k";
            parts[SlotCount + 1] = WithPartner ? "W" : "w";
            parts[SlotCount + 2] = Opponents.ToString(CultureInfo.InvariantCulture);
            string key = string.Join(' ', parts);
            return UsesRange
                ? key + " R:" + OpponentRange.Format() + " B:" + BluffPercent.ToString(CultureInfo.InvariantCulture)
                : key;
        }
    }

    /// <summary>Random opponents play a range narrower than any two (mirrors SimulationSetup.HasOpponentRange).</summary>
    public bool UsesRange => EngineOpponents > 0 && !OpponentRange.IsAnyTwo;

    /// <summary>
    /// The preset the range equals in the active <see cref="PresetStyle"/> (position in
    /// <see cref="Range.PresetNames"/>), or −1 for a custom range.
    /// </summary>
    public int RangePresetIndex
    {
        get
        {
            for (int i = 0; i < Range.PresetNames.Count; i++)
            {
                if (OpponentRange.Equals(Range.Preset(Range.PresetNames[i], PresetStyle)))
                {
                    return i;
                }
            }

            return -1;
        }
    }

    /// <summary>"Any two", "Loose", "Standard", "Tight", or "Custom" when the range matches no preset.</summary>
    public string RangeLabel => RangePresetIndex is int i and >= 0 ? RangePresetLabels[i] : "Custom";

    public bool IsCustomRange => RangePresetIndex < 0;

    /// <summary>The one-line caption under the Odds | Feel switch.</summary>
    public string PresetStyleCaption => PresetStyle == PresetStyle.Feel
        ? "the hands real players play"
        : "strongest hands vs a random hand";

    /// <summary>
    /// <see cref="FeelTag"/> while Feel is on and the range is the Loose, Standard or Tight preset; otherwise "" (Odds,
    /// Any two and Custom never show a tag).
    /// </summary>
    public string RangePresetTag =>
        PresetStyle == PresetStyle.Feel && RangePresetIndex is >= 1 and <= 3 ? FeelTag : "";

    /// <summary>The range tab's header, e.g. "Tight · 134 combos · 10.1% of hands".</summary>
    public string RangeHeaderText =>
        $"{RangeLabel} · {OpponentRange.Combos.ToString(CultureInfo.InvariantCulture)} combos · {PercentFormat.Value(OpponentRange.Percent)}% of hands";

    /// <summary>The caption over the headline when a range is set (index.html eqBlock capMain).</summary>
    public string RangeHeadlineCaption => BluffPercent > 0
        ? $"vs their range + {BluffPercent.ToString(CultureInfo.InvariantCulture)}% bluffs"
        : "vs their range";

    /// <summary>The "vs any two cards" result, only while a range is in effect (null in the single-number view).</summary>
    public OddsSnapshot? AnyTwoOdds => UsesRange ? Odds?.AnyTwo : null;

    /// <summary>Both equities are shown: "vs any two cards" and "vs their range" (the headline).</summary>
    public bool IsDual => AnyTwoOdds is not null;

    /// <summary>The snapshot the headline shows: the vs-range half in a dual run, otherwise the run itself.</summary>
    public OddsSnapshot? HeadlineOdds => Odds?.VsRange ?? Odds;

    /// <summary>
    /// The headline's run has counted everything. In a dual run the top-level IsComplete needs both halves, and an
    /// exact vs-range half can sit beside a Monte Carlo any-two half that never completes, so this follows the
    /// vs-range half.
    /// </summary>
    public bool HeadlineComplete => HeadlineOdds?.IsComplete ?? false;

    public bool HeadsUp => KnownOn && !WithPartner;

    public bool IsPartnerMode => KnownOn && WithPartner;

    public bool AnyCard => Slots.Any(c => c is not null);

    /// <summary>The count the stepper shows (0 in heads-up).</summary>
    public int ShownOpponents => HeadsUp ? 0 : Opponents;

    public Card[] YouCards => Pick(You1, You2);

    public Card[] KnownCards => Pick(Known1, Known2);

    public Card[] BoardCards => Pick(Flop1, Flop2, Flop3, Turn, River);

    private Card[] Pick(params int[] indices) =>
        indices.Where(i => Slots[i] is not null).Select(i => Slots[i]!.Value).ToArray();

    private bool Has(int slot) => Slots[slot] is not null;

    /// <summary>The one-sentence reason odds can't run, or null (index.html gate()).</summary>
    public string? Gate()
    {
        // The engine rejects an empty range ("The opponent range is empty."), so it blocks like a missing card.
        string? rangeGate = EngineOpponents > 0 && OpponentRange.IsEmpty ? "Pick at least one hand in the opponent range" : null;
        if (!AnyCard)
        {
            return rangeGate; // empty deal: fully random, as in 2009
        }

        int you = YouCards.Length;
        int flop = (Has(Flop1) ? 1 : 0) + (Has(Flop2) ? 1 : 0) + (Has(Flop3) ? 1 : 0);
        if (you == 0)
        {
            return "Pick your two hole cards";
        }

        if (you < 2)
        {
            return "Pick your second hole card";
        }

        if (KnownOn && KnownCards.Length < 2)
        {
            return $"Pick the {(WithPartner ? "partner's" : "known hand's")} two cards, or switch it off";
        }

        if ((flop > 0 && flop < 3) || (flop < 3 && (Has(Turn) || Has(River))))
        {
            return $"Finish the flop first ({flop} of 3 cards)";
        }

        if (Has(River) && !Has(Turn))
        {
            return "Add the turn before the river";
        }

        if (KnownOn && WithPartner && Opponents == 0)
        {
            return "Partner mode needs at least one random opponent";
        }

        return rangeGate;
    }

    /// <summary>index.html stage().</summary>
    public string StageText()
    {
        int n = BoardCards.Length;
        if (!AnyCard)
        {
            return "Preflop · random deal";
        }

        return n >= 5 ? "River" : n == 4 ? "Turn" : n >= 3 ? "Flop" : n > 0 ? "Flop, incomplete" : "Preflop";
    }

    /// <summary>index.html modeText(): the bold part and the rest.</summary>
    public (string Bold, string Tail) ModeChip()
    {
        if (KnownOn && !WithPartner)
        {
            return ("Heads-up", "vs known hand");
        }

        if (KnownOn)
        {
            return ("Team", $"you + partner vs {Opponents} random");
        }

        if (Opponents == 0)
        {
            return ("Solo", "hand odds only");
        }

        return ($"vs {Opponents} random", Opponents == 1 ? "opponent" : "opponents");
    }

    /// <summary>index.html owner(): who holds a card, for the deck's used state and owner dot.</summary>
    public CardOwner OwnerOf(Card card)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (Slots[i] == card)
            {
                return i < 2 ? CardOwner.You : i < 4 ? (WithPartner ? CardOwner.Partner : CardOwner.Known) : CardOwner.Board;
            }
        }

        return CardOwner.None;
    }

    /// <summary>An exact enumeration that has not finished: its tally is part-done, not an estimate (the headline
    /// half in a dual run; the top-level IsExact already mirrors it).</summary>
    public bool IsEnumerating => Odds is { IsExact: true } && !HeadlineComplete;

    /// <summary>An exact enumeration that has counted every deal (the headline half in a dual run).</summary>
    public bool IsExactComplete => Odds is { IsExact: true } && HeadlineComplete;

    public string StatusText => RunState switch
    {
        RunState.Running => IsEnumerating ? "Enumerating" : "Running",
        RunState.ExactFinished => "Exact · finished",
        RunState.Blocked => "Waiting for cards",
        _ => "Paused",
    };

    /// <summary>
    /// The made-hand line for seat 0 (you) or 1 (known/partner): "Random deal" for the empty deal; "Now: …" before
    /// the river and "Final: …" on it, named by the engine's <see cref="HandNamer"/>. Null when there is no line.
    /// </summary>
    public (string Label, string Text)? MadeHandLine(int seat)
    {
        if (!AnyCard)
        {
            return seat == 0 ? ("Random deal", "no cards picked, so every hand is dealt at random") : null;
        }

        var hole = seat == 0 ? YouCards : KnownCards;
        var board = BoardCards;
        if (hole.Length != 2 || board.Length is not (0 or 3 or 4 or 5))
        {
            return null;
        }

        if (board.Length == 0)
        {
            // Preflop: a pocket pair (mock state b, "Now: Pair of Aces"), else the high card and its kicker
            // (mock state g, "Now: Ace high (J kicker)").
            if (hole[0].Rank == hole[1].Rank)
            {
                return ("Now", $"Pair of {Plural(hole[0].Rank)}");
            }

            var (high, low) = hole[0].Rank > hole[1].Rank ? (hole[0], hole[1]) : (hole[1], hole[0]);
            return ("Now", $"{Word(high.Rank)} high ({low.ToString()[..1]} kicker)");
        }

        int rank = BestRank(hole, board);
        return (board.Length == 5 ? "Final" : "Now", HandNamer.Name(rank));
    }

    /// <summary>Best (lowest) rank class from the hole cards and a 3, 4 or 5 card board.</summary>
    public static int BestRank(Card[] hole, Card[] board)
    {
        var all = hole.Concat(board).ToArray();
        var ranker = HandRanker.Shared;
        if (all.Length == 7)
        {
            return ranker.Evaluate7(all);
        }

        if (all.Length == 5)
        {
            return ranker.Evaluate5(all);
        }

        // Six cards: the best of the six 5-card subsets (lower rank is better).
        int best = int.MaxValue;
        Span<Card> five = stackalloc Card[5];
        for (int skip = 0; skip < all.Length; skip++)
        {
            int p = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (i != skip)
                {
                    five[p++] = all[i];
                }
            }

            best = Math.Min(best, ranker.Evaluate5(five));
        }

        return best;
    }

    private static string Plural(int rank) => rank switch
    {
        14 => "Aces",
        13 => "Kings",
        12 => "Queens",
        11 => "Jacks",
        10 => "Tens",
        9 => "Nines",
        8 => "Eights",
        7 => "Sevens",
        6 => "Sixes",
        5 => "Fives",
        4 => "Fours",
        3 => "Threes",
        _ => "Twos",
    };

    private static string Word(int rank) => rank switch
    {
        14 => "Ace",
        13 => "King",
        12 => "Queen",
        11 => "Jack",
        10 => "Ten",
        9 => "Nine",
        8 => "Eight",
        7 => "Seven",
        6 => "Six",
        5 => "Five",
        4 => "Four",
        3 => "Three",
        _ => "Two",
    };

    // ---- the engine run ----

    /// <summary>
    /// The engine setup for this deal (heads-up plays no random opponents). The range goes in only while it is in
    /// effect (<see cref="UsesRange"/>): with no random opponents an empty range would otherwise fail the engine's
    /// validation although nobody plays it.
    /// </summary>
    public SimulationSetup ToSetup() => new()
    {
        PlayerHole = YouCards,
        SecondHole = KnownOn ? KnownCards : [],
        IsPartner = KnownOn && WithPartner,
        RandomOpponents = HeadsUp ? 0 : Opponents,
        Board = BoardCards,
        OpponentRange = UsesRange ? OpponentRange : null,
        BluffPercent = BluffPercent,
    };

    /// <summary>Random opponents the engine plays (0 in heads-up).</summary>
    public int EngineOpponents => HeadsUp ? 0 : Opponents;

    // ---- footer (index.html results() foot) ----
    public string FooterHandsLabel =>
        Odds is { IsExact: true } ? (EngineOpponents == 0 ? "Runouts enumerated" : "Deals enumerated") : "Hands simulated";

    /// <summary>
    /// Hands simulated, or the distinct deals when exact: the engine enumerates random opponents as ordered
    /// groups, so the shown count divides by k! for k random opponents (state c: 893,970 / 2 = 446,985).
    /// </summary>
    public long ShownHands
    {
        get
        {
            if (Odds is null)
            {
                return 0;
            }

            if (!Odds.IsExact)
            {
                return Odds.Hands;
            }

            return Odds.Hands / OpponentOrderings;
        }
    }

    /// <summary>The distinct deals an exact run enumerates, divided by the same k! as <see cref="ShownHands"/> (the
    /// headline half's own count in a dual run; the top level holds the larger of the two).</summary>
    public long ShownDeals => HeadlineOdds is null ? 0 : HeadlineOdds.DealCount / OpponentOrderings;

    /// <summary>"2 × " before the hands and speed of a dual Monte Carlo run (two simulations at once).</summary>
    private string DualPrefix => IsDual && Odds is { IsExact: false } ? "2 × " : "";

    /// <summary>k! for k random opponents: the orderings the engine counts as separate deals.</summary>
    private long OpponentOrderings
    {
        get
        {
            long factorial = 1;
            for (int i = 2; i <= EngineOpponents; i++)
            {
                factorial *= i;
            }

            return factorial;
        }
    }

    /// <summary>The count; "hands / deals" while an exact run is still enumerating.</summary>
    public string FooterHandsValue => IsEnumerating
        ? $"{ShownHands.ToString("N0", CultureInfo.InvariantCulture)} / {ShownDeals.ToString("N0", CultureInfo.InvariantCulture)}"
        : DualPrefix + ShownHands.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>Just the enumerated count ("73,728"): the footer's fallback when "hands / deals" overruns its cell.</summary>
    public string FooterHandsCount => ShownHands.ToString("N0", CultureInfo.InvariantCulture);

    public string FooterSpeedLabel => IsEnumerating ? "Elapsed" : Odds is { IsExact: true } ? "Finished in" : "Speed";

    public string FooterSpeedValue
    {
        get
        {
            if (Odds is null)
            {
                return "—";
            }

            if (Odds.IsExact)
            {
                double seconds = Odds.HandsPerSecond > 0 ? Odds.Hands / Odds.HandsPerSecond : 0;
                return seconds < 0.01 ? "< 0.01 s" : seconds.ToString("0.00", CultureInfo.InvariantCulture) + " s";
            }

            return DualPrefix + (Odds.HandsPerSecond / 1e6).ToString("0.0", CultureInfo.InvariantCulture) + "M/s";
        }
    }

    public string FooterMethodValue => Odds is null ? "—" : Odds.IsExact ? "Exact" : IsDual ? "Monte Carlo ×2" : "Monte Carlo";
}
