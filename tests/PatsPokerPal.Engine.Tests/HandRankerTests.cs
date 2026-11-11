using PatsPokerPal.Engine;

namespace PatsPokerPal.Engine.Tests;

public class HandRankerTests
{
    private static readonly HandRanker Ranker = HandRanker.Shared;

    [Fact]
    public void Every_rank_class_has_a_hand_that_ranks_back_to_it()
    {
        for (int r = 1; r <= HandRanker.RankCount; r++)
        {
            Assert.Equal(r, Ranker.Evaluate5(Ranker.ExampleHand(r)));
        }
    }

    [Fact]
    public void All_7462_classes_are_in_strictly_descending_strength()
    {
        // Independent comparator (port of docs/legacy-tools/check_order.py `key`).
        for (int r = 1; r < HandRanker.RankCount; r++)
        {
            int[] better = Key(Ranker.ExampleHand(r));
            int[] worse = Key(Ranker.ExampleHand(r + 1));
            Assert.True(Compare(better, worse) > 0, $"rank {r} should beat rank {r + 1}");
        }
    }

    [Fact]
    public void Categories_match_the_legacy_golden_names()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "names.tsv");
        var lines = File.ReadAllLines(path).Where(l => l.Trim().Length > 0).ToArray();
        Assert.Equal(HandRanker.RankCount, lines.Length);

        foreach (string line in lines)
        {
            string[] parts = line.Split('\t');
            int rank = int.Parse(parts[0].Trim());
            string name = parts[1].Trim();
            Assert.True(HandRanker.Category(rank) == LegacyCategory(name), $"rank {rank} '{name}'");
        }
    }

    [Theory]
    [InlineData(1, HandCategory.StraightFlush)]
    [InlineData(10, HandCategory.StraightFlush)]
    [InlineData(11, HandCategory.FourOfAKind)]
    [InlineData(166, HandCategory.FourOfAKind)]
    [InlineData(167, HandCategory.FullHouse)]
    [InlineData(322, HandCategory.FullHouse)]
    [InlineData(323, HandCategory.Flush)]
    [InlineData(1599, HandCategory.Flush)]
    [InlineData(1600, HandCategory.Straight)]
    [InlineData(1609, HandCategory.Straight)]
    [InlineData(1610, HandCategory.ThreeOfAKind)]
    [InlineData(2467, HandCategory.ThreeOfAKind)]
    [InlineData(2468, HandCategory.TwoPair)]
    [InlineData(3325, HandCategory.TwoPair)]
    [InlineData(3326, HandCategory.Pair)]
    [InlineData(6185, HandCategory.Pair)]
    [InlineData(6186, HandCategory.HighCard)]
    [InlineData(7462, HandCategory.HighCard)]
    public void Category_bands_match_the_legacy_scale(int rank, HandCategory expected)
    {
        Assert.Equal(expected, HandRanker.Category(rank));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7463)]
    public void Category_rejects_ranks_outside_the_scale(int rank)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => HandRanker.Category(rank));
    }

    [Fact]
    public void Wheel_is_a_five_high_straight()
    {
        int rank = Ranker.Evaluate7(Card.ParseMany("Ah 2c 3d 4s 5h Kc Qd"));
        Assert.Equal(1609, rank);
        Assert.Equal("Straight, Five-High", HandNamer.Name(rank));
    }

    [Fact]
    public void Wheel_with_a_six_is_a_six_high_straight()
    {
        int rank = Ranker.Evaluate7(Card.ParseMany("6h 2c 3d 4s 5h Kc Qd"));
        Assert.Equal(1608, rank);
        Assert.Equal("Straight, Six-High", HandNamer.Name(rank));
    }

    [Fact]
    public void Steel_wheel_is_a_five_high_straight_flush()
    {
        int rank = Ranker.Evaluate7(Card.ParseMany("Ah 2h 3h 4h 5h Kc Qd"));
        Assert.Equal(10, rank);
        Assert.Equal("Straight Flush, Five-High", HandNamer.Name(rank));
    }

    [Fact]
    public void Flush_beats_the_straight_in_the_same_seven_cards()
    {
        int rank = Ranker.Evaluate7(Card.ParseMany("2h 5h 9h Jh Kh Ts Qd"));
        Assert.Equal(980, rank);
        Assert.Equal(HandCategory.Flush, HandRanker.Category(rank));
    }

    [Fact]
    public void Kicker_decides_queen_jack_over_queen_ten()
    {
        int qj = Ranker.Evaluate7(Card.ParseMany("Qh Jc Ad Kc 8h 7s 2d"));
        int qt = Ranker.Evaluate7(Card.ParseMany("Qs Tc Ad Kc 8h 7s 2d"));
        Assert.Equal(6187, qj);
        Assert.Equal(6195, qt);
        Assert.True(qj < qt);
    }

    [Fact]
    public void Board_plays_so_queen_three_and_queen_four_split()
    {
        int q3 = Ranker.Evaluate7(Card.ParseMany("Qh 3c Ad Kc 8h 7s 2d"));
        int q4 = Ranker.Evaluate7(Card.ParseMany("Qs 4c Ad Kc 8h 7s 2d"));
        Assert.Equal(6209, q3);
        Assert.Equal(q3, q4);
    }

    [Fact]
    public void Evaluate7_is_the_best_of_the_21_subsets()
    {
        var rng = new Random(7);
        for (int n = 0; n < 2000; n++)
        {
            var seven = Deck.All.OrderBy(_ => rng.Next()).Take(7).ToArray();
            int best = int.MaxValue;
            for (int a = 0; a < 7; a++)
            {
                for (int b = a + 1; b < 7; b++)
                {
                    var five = seven.Where((_, i) => i != a && i != b).ToArray();
                    best = Math.Min(best, Ranker.Evaluate5(five));
                }
            }

            Assert.Equal(best, Ranker.Evaluate7(seven));
        }
    }

    [Fact]
    public void Constructing_a_ranker_allocates_under_10_MB()
    {
        // Touch the shared instance first so its one-off static init isn't counted.
        _ = HandRanker.Shared;
        long before = GC.GetAllocatedBytesForCurrentThread();
        var ranker = new HandRanker();
        long after = GC.GetAllocatedBytesForCurrentThread();
        GC.KeepAlive(ranker);
        Assert.True(after - before < 10L * 1024 * 1024, $"allocated {after - before} bytes");
    }

    private static HandCategory LegacyCategory(string name)
    {
        if (name == "Royal Flush" || name.EndsWith("Straight Flush", StringComparison.Ordinal))
        {
            return HandCategory.StraightFlush;
        }

        if (name.StartsWith("Four of a Kind", StringComparison.Ordinal))
        {
            return HandCategory.FourOfAKind;
        }

        if (name.StartsWith("Full House", StringComparison.Ordinal))
        {
            return HandCategory.FullHouse;
        }

        if (name.EndsWith("-High Flush", StringComparison.Ordinal))
        {
            return HandCategory.Flush;
        }

        if (name.EndsWith("-High Straight", StringComparison.Ordinal))
        {
            return HandCategory.Straight;
        }

        if (name.StartsWith("Three of a Kind", StringComparison.Ordinal))
        {
            return HandCategory.ThreeOfAKind;
        }

        if (name.StartsWith("Two Pair", StringComparison.Ordinal))
        {
            return HandCategory.TwoPair;
        }

        if (name.StartsWith("Pair of", StringComparison.Ordinal))
        {
            return HandCategory.Pair;
        }

        if (name.EndsWith("-High", StringComparison.Ordinal))
        {
            return HandCategory.HighCard;
        }

        throw new InvalidOperationException($"Unrecognised legacy name '{name}'.");
    }

    /// <summary>Category number (8 = straight flush .. 0 = high card) then the ordered tiebreak ranks.</summary>
    internal static int[] Key(Card[] five)
    {
        bool flush = five.All(c => c.Suit == five[0].Suit);
        var groups = five.GroupBy(c => c.Rank)
            .Select(g => (Rank: g.Key, Count: g.Count()))
            .OrderByDescending(g => g.Count)
            .ThenByDescending(g => g.Rank)
            .ToArray();
        int[] shape = groups.Select(g => g.Count).ToArray();
        int[] ranks = groups.Select(g => g.Rank).ToArray();
        int[] distinct = five.Select(c => c.Rank).Distinct().OrderByDescending(r => r).ToArray();

        int straightHigh = 0;
        if (distinct.Length == 5)
        {
            if (distinct[0] - distinct[4] == 4)
            {
                straightHigh = distinct[0];
            }

            if (Same(distinct, 14, 5, 4, 3, 2))
            {
                straightHigh = 5;
            }
        }

        if (straightHigh > 0 && flush)
        {
            return [8, straightHigh];
        }

        if (Same(shape, 4, 1))
        {
            return [7, .. ranks];
        }

        if (Same(shape, 3, 2))
        {
            return [6, .. ranks];
        }

        if (flush)
        {
            return [5, .. distinct];
        }

        if (straightHigh > 0)
        {
            return [4, straightHigh];
        }

        if (Same(shape, 3, 1, 1))
        {
            return [3, .. ranks];
        }

        if (Same(shape, 2, 2, 1))
        {
            return [2, .. ranks];
        }

        if (Same(shape, 2, 1, 1, 1))
        {
            return [1, .. ranks];
        }

        return [0, .. distinct];
    }

    private static bool Same(int[] actual, params int[] expected)
    {
        if (actual.Length != expected.Length)
        {
            return false;
        }

        for (int i = 0; i < actual.Length; i++)
        {
            if (actual[i] != expected[i])
            {
                return false;
            }
        }

        return true;
    }

    private static int Compare(int[] a, int[] b)
    {
        for (int i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            if (a[i] != b[i])
            {
                return a[i].CompareTo(b[i]);
            }
        }

        return a.Length.CompareTo(b.Length);
    }
}
