namespace PatsPokerPal.Engine;

/// <summary>
/// Generates hand names (with kickers) from a rank class's descriptor. Every one of the
/// 7,462 classes gets a distinct name because every descriptor field that distinguishes
/// classes within a category appears in the name.
/// </summary>
public static class HandNamer
{
    public static string Name(int rank) => Name(HandRanker.Shared.Describe(rank));

    public static string Name(HandDescriptor d)
    {
        static string W(byte r) => RankText.Word(r);
        static string P(byte r) => RankText.Plural(r);
        static string L(byte r) => RankText.Letter(r);

        return d.Category switch
        {
            HandCategory.StraightFlush when d.R1 == 14 => "Royal Flush",
            HandCategory.StraightFlush => $"Straight Flush, {W(d.R1)}-High",
            HandCategory.FourOfAKind => $"Four of a Kind, {P(d.R1)} ({W(d.R5)} kicker)",
            HandCategory.FullHouse => $"Full House, {P(d.R1)} full of {P(d.R4)}",
            HandCategory.Flush => $"Flush, {W(d.R1)}-High ({L(d.R1)} {L(d.R2)} {L(d.R3)} {L(d.R4)} {L(d.R5)})",
            HandCategory.Straight => $"Straight, {W(d.R1)}-High",
            HandCategory.ThreeOfAKind => $"Three of a Kind, {P(d.R1)} ({L(d.R4)} {L(d.R5)} kickers)",
            HandCategory.TwoPair => $"Two Pair, {P(d.R1)} and {P(d.R3)} ({L(d.R5)} kicker)",
            HandCategory.Pair => $"Pair of {P(d.R1)} ({L(d.R3)} {L(d.R4)} {L(d.R5)} kickers)",
            HandCategory.HighCard => $"High Card, {W(d.R1)} ({L(d.R2)} {L(d.R3)} {L(d.R4)} {L(d.R5)})",
            _ => throw new ArgumentOutOfRangeException(nameof(d), d, "Unknown hand category."),
        };
    }
}
