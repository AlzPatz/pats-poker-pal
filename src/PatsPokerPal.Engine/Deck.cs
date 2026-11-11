using System.Collections.Immutable;

namespace PatsPokerPal.Engine;

public static class Deck
{
    /// <summary>The 52 cards, ordered by <see cref="Card.Index"/>.</summary>
    public static readonly ImmutableArray<Card> All =
        Enumerable.Range(0, 52).Select(Card.FromIndex).ToImmutableArray();

    /// <summary>The cards not in <paramref name="used"/>, in index order.</summary>
    public static Card[] Remaining(ReadOnlySpan<Card> used)
    {
        Span<bool> taken = stackalloc bool[52];
        int takenCount = 0;
        foreach (var card in used)
        {
            if (!taken[card.Index])
            {
                taken[card.Index] = true;
                takenCount++;
            }
        }

        var remaining = new Card[52 - takenCount];
        int n = 0;
        for (int i = 0; i < 52; i++)
        {
            if (!taken[i])
            {
                remaining[n++] = All[i];
            }
        }

        return remaining;
    }
}
