using PatsPokerPal.Engine;

namespace PatsPokerPal.Engine.Tests;

public class HandNamerTests
{
    private static readonly HandRanker Ranker = HandRanker.Shared;

    [Fact]
    public void All_7462_names_are_distinct()
    {
        var names = new HashSet<string>();
        for (int r = 1; r <= HandRanker.RankCount; r++)
        {
            names.Add(HandNamer.Name(r));
        }

        Assert.Equal(HandRanker.RankCount, names.Count);
    }

    [Theory]
    [InlineData("As Ks Qs Js Ts", 1, "Royal Flush")]
    [InlineData("Kh Qh Jh Th 9h", 2, "Straight Flush, King-High")]
    [InlineData("As Ah Ad Ac Kd", 11, "Four of a Kind, Aces (King kicker)")]
    [InlineData("As Ah Ad Ks Kh", 167, "Full House, Aces full of Kings")]
    [InlineData("Ad Kd 9d 7d 3d", 0, "Flush, Ace-High (A K 9 7 3)")]
    [InlineData("Ts 9h 8d 7c 6s", 1604, "Straight, Ten-High")]
    [InlineData("Qs Qh Qd As 9c", 0, "Three of a Kind, Queens (A 9 kickers)")]
    [InlineData("As Ah Ks Kh Qd", 2468, "Two Pair, Aces and Kings (Q kicker)")]
    [InlineData("Ks Kh As Qd 9c", 0, "Pair of Kings (A Q 9 kickers)")]
    [InlineData("As Kh 9d 7c 3s", 0, "Ace high (K 9 7 3)")]
    [InlineData("5d 4d 3d 2d Ad", 10, "Straight Flush, Five-High")]
    [InlineData("5d 4c 3h 2s Ad", 1609, "Straight, Five-High")]
    public void Names_follow_the_ticket_formats(string cards, int expectedRank, string expectedName)
    {
        int rank = Ranker.Evaluate5(Card.ParseMany(cards));
        if (expectedRank != 0)
        {
            Assert.Equal(expectedRank, rank);
        }

        Assert.Equal(expectedName, HandNamer.Name(rank));
    }

    [Fact]
    public void Names_carry_the_category_of_their_rank()
    {
        for (int r = 1; r <= HandRanker.RankCount; r++)
        {
            string name = HandNamer.Name(r);
            if (HandRanker.Category(r) == HandCategory.HighCard)
            {
                // "Ace high (K 9 7 3)": word, lowercase "high", no comma.
                Assert.Contains(" high (", name);
                Assert.DoesNotContain(",", name);
                continue;
            }

            string expectedPrefix = HandRanker.Category(r) switch
            {
                HandCategory.StraightFlush => r == 1 ? "Royal Flush" : "Straight Flush, ",
                HandCategory.FourOfAKind => "Four of a Kind, ",
                HandCategory.FullHouse => "Full House, ",
                HandCategory.Flush => "Flush, ",
                HandCategory.Straight => "Straight, ",
                HandCategory.ThreeOfAKind => "Three of a Kind, ",
                HandCategory.TwoPair => "Two Pair, ",
                HandCategory.Pair => "Pair of ",
                _ => throw new InvalidOperationException($"Unexpected category for rank {r}."),
            };
            Assert.StartsWith(expectedPrefix, name);
        }
    }
}
