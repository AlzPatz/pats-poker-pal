using System.Diagnostics.CodeAnalysis;

namespace PatsPokerPal.Engine;

/// <summary>Card suit, in the order ♠ ♥ ♦ ♣.</summary>
public enum Suit
{
    Spades,
    Hearts,
    Diamonds,
    Clubs,
}

/// <summary>A playing card: rank 2..14 (Two..Ace) and a suit. There is no "no card" value.</summary>
public readonly record struct Card
{
    public const int MinRank = 2;
    public const int MaxRank = 14;

    public Card(int rank, Suit suit)
    {
        if (rank < MinRank || rank > MaxRank)
        {
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "Rank must be 2..14.");
        }

        if ((uint)suit > (uint)Suit.Clubs)
        {
            throw new ArgumentOutOfRangeException(nameof(suit), suit, "Unknown suit.");
        }

        Rank = rank;
        Suit = suit;
    }

    public int Rank { get; }

    public Suit Suit { get; }

    /// <summary>Dense index 0..51.</summary>
    public int Index => (Rank - MinRank) * 4 + (int)Suit;

    /// <summary>True for a card built through the constructor (false for <c>default(Card)</c>).</summary>
    public bool IsValid => Rank >= MinRank && Rank <= MaxRank;

    public static Card FromIndex(int index)
    {
        if (index < 0 || index > 51)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Index must be 0..51.");
        }

        return new Card(index / 4 + MinRank, (Suit)(index % 4));
    }

    public static Card Parse(string text)
    {
        if (!TryParse(text, out var card))
        {
            throw new FormatException($"'{text}' is not a card (expected e.g. \"As\", \"Td\", \"2c\").");
        }

        return card;
    }

    public static bool TryParse([NotNullWhen(true)] string? text, out Card card)
    {
        card = default;
        if (text is null || text.Length != 2)
        {
            return false;
        }

        int rank = char.ToUpperInvariant(text[0]) switch
        {
            'A' => 14,
            'K' => 13,
            'Q' => 12,
            'J' => 11,
            'T' => 10,
            >= '2' and <= '9' and var c => c - '0',
            _ => 0,
        };

        Suit? suit = char.ToLowerInvariant(text[1]) switch
        {
            's' => Suit.Spades,
            'h' => Suit.Hearts,
            'd' => Suit.Diamonds,
            'c' => Suit.Clubs,
            _ => null,
        };

        if (rank == 0 || suit is null)
        {
            return false;
        }

        card = new Card(rank, suit.Value);
        return true;
    }

    /// <summary>Parses a space-separated list such as "Ah Kh" (empty or whitespace gives no cards).</summary>
    public static Card[] ParseMany(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Parse)
            .ToArray();

    public override string ToString() => RankText.Letter(Rank) + SuitLetter(Suit);

    private static string SuitLetter(Suit suit) => suit switch
    {
        Suit.Spades => "s",
        Suit.Hearts => "h",
        Suit.Diamonds => "d",
        _ => "c",
    };
}

/// <summary>Rank spellings used by card formatting and hand names.</summary>
internal static class RankText
{
    private static readonly string[] Letters =
        ["", "", "2", "3", "4", "5", "6", "7", "8", "9", "T", "J", "Q", "K", "A"];

    private static readonly string[] Words =
        ["", "", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Jack", "Queen", "King", "Ace"];

    private static readonly string[] Plurals =
        ["", "", "Twos", "Threes", "Fours", "Fives", "Sixes", "Sevens", "Eights", "Nines", "Tens", "Jacks", "Queens", "Kings", "Aces"];

    public static string Letter(int rank) => Letters[rank];

    public static string Word(int rank) => Words[rank];

    public static string Plural(int rank) => Plurals[rank];
}
