using System.Globalization;
using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Ui;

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

    // ---- derived ----

    /// <summary>
    /// Everything the engine run depends on (the nine slots, the known-hand switch, partner mode and opponents):
    /// the engine host restarts the run whenever this changes.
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
            return string.Join(' ', parts);
        }
    }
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
        if (!AnyCard)
        {
            return null; // empty deal: fully random, as in 2009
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

        return null;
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

    /// <summary>An exact enumeration that has not finished: its tally is part-done, not an estimate.</summary>
    public bool IsEnumerating => Odds is { IsExact: true, IsComplete: false };

    /// <summary>An exact enumeration that has counted every deal.</summary>
    public bool IsExactComplete => Odds is { IsExact: true, IsComplete: true };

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
            // Preflop: only a pocket pair is a made hand worth naming (mock state b, "Now: Pair of Aces").
            return hole[0].Rank == hole[1].Rank ? ("Now", $"Pair of {Plural(hole[0].Rank)}") : null;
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

    // ---- the engine run ----

    /// <summary>The engine setup for this deal (heads-up plays no random opponents).</summary>
    public SimulationSetup ToSetup() => new()
    {
        PlayerHole = YouCards,
        SecondHole = KnownOn ? KnownCards : [],
        IsPartner = KnownOn && WithPartner,
        RandomOpponents = HeadsUp ? 0 : Opponents,
        Board = BoardCards,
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

    /// <summary>The distinct deals an exact run enumerates, divided by the same k! as <see cref="ShownHands"/>.</summary>
    public long ShownDeals => Odds is null ? 0 : Odds.DealCount / OpponentOrderings;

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
        : ShownHands.ToString("N0", CultureInfo.InvariantCulture);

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

            return (Odds.HandsPerSecond / 1e6).ToString("0.0", CultureInfo.InvariantCulture) + "M/s";
        }
    }

    public string FooterMethodValue => Odds is null ? "—" : Odds.IsExact ? "Exact" : "Monte Carlo";
}
