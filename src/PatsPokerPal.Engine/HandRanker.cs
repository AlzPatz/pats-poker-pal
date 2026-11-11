namespace PatsPokerPal.Engine;

/// <summary>
/// Cactus-Kev prime-product hand ranker, ported from the legacy <c>PokerHandRanker</c>
/// (<c>CalculateHandRanksByCardValues</c> / <c>CalculateHandRanksByFlush</c>).
/// Rank 1 (royal flush) .. 7462 (7-5-4-3-2), lower is better.
/// Unlike the legacy class it keeps only the 7,462 real entries in two dictionaries
/// instead of ~543 MB of directly indexed arrays (B9).
/// </summary>
public sealed class HandRanker
{
    public const int RankCount = 7462;

    private const int NonFlushClasses = 6175;
    private const int FlushClasses = 1287;

    /// <summary>Primes for ranks 2..14, as the legacy table (<c>PokerHandRanker.cs:37-51</c>).</summary>
    private static readonly int[] Primes = [0, 0, 2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41];

    private readonly Dictionary<int, ushort> _nonFlush = new(NonFlushClasses);
    private readonly Dictionary<int, ushort> _flush = new(FlushClasses);
    private readonly HandDescriptor[] _byRank = new HandDescriptor[RankCount + 1];

    /// <summary>Process-wide instance; reads are thread-safe once built.</summary>
    public static HandRanker Shared { get; } = new();

    public HandRanker()
    {
        BuildNonFlush();
        BuildFlush();
    }

    /// <summary>Rank of exactly five cards.</summary>
    public int Evaluate5(ReadOnlySpan<Card> five)
    {
        if (five.Length != 5)
        {
            throw new ArgumentException("Exactly five cards are required.", nameof(five));
        }

        int product = Primes[five[0].Rank] * Primes[five[1].Rank] * Primes[five[2].Rank]
            * Primes[five[3].Rank] * Primes[five[4].Rank];
        var suit = five[0].Suit;
        bool flush = five[1].Suit == suit && five[2].Suit == suit && five[3].Suit == suit && five[4].Suit == suit;
        return flush ? _flush[product] : _nonFlush[product];
    }

    /// <summary>Best (lowest) rank over the 21 five-card subsets of seven cards.</summary>
    public int Evaluate7(ReadOnlySpan<Card> seven)
    {
        if (seven.Length != 7)
        {
            throw new ArgumentException("Exactly seven cards are required.", nameof(seven));
        }

        Span<int> primes = stackalloc int[7];
        Span<int> suitCounts = stackalloc int[4];
        for (int k = 0; k < 7; k++)
        {
            primes[k] = Primes[seven[k].Rank];
            suitCounts[(int)seven[k].Suit]++;
        }

        // A flush subset needs five of one suit among the seven; otherwise skip the suit test.
        int flushSuit = -1;
        for (int s = 0; s < 4; s++)
        {
            if (suitCounts[s] >= 5)
            {
                flushSuit = s;
            }
        }

        int best = int.MaxValue;

        // The legacy "moving hole": drop cards hole1 and hole2, rank the other five.
        for (int hole1 = 0; hole1 < 6; hole1++)
        {
            for (int hole2 = hole1 + 1; hole2 < 7; hole2++)
            {
                int product = 1;
                bool flush = flushSuit >= 0;
                for (int k = 0; k < 7; k++)
                {
                    if (k == hole1 || k == hole2)
                    {
                        continue;
                    }

                    product *= primes[k];
                    if (flush && (int)seven[k].Suit != flushSuit)
                    {
                        flush = false;
                    }
                }

                int rank = flush ? _flush[product] : _nonFlush[product];
                if (rank < best)
                {
                    best = rank;
                }
            }
        }

        return best;
    }

    /// <summary>Category band of a rank (SF 1-10, 4K 11-166, FH 167-322, FL 323-1599, ST 1600-1609,
    /// 3K 1610-2467, 2P 2468-3325, 1P 3326-6185, HC 6186-7462).</summary>
    public static HandCategory Category(int rank)
    {
        if (rank < 1 || rank > RankCount)
        {
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "Rank must be 1..7462.");
        }

        return rank switch
        {
            <= 10 => HandCategory.StraightFlush,
            <= 166 => HandCategory.FourOfAKind,
            <= 322 => HandCategory.FullHouse,
            <= 1599 => HandCategory.Flush,
            <= 1609 => HandCategory.Straight,
            <= 2467 => HandCategory.ThreeOfAKind,
            <= 3325 => HandCategory.TwoPair,
            <= 6185 => HandCategory.Pair,
            _ => HandCategory.HighCard,
        };
    }

    /// <summary>The canonical ranks of a rank class.</summary>
    public HandDescriptor Describe(int rank)
    {
        if (rank < 1 || rank > RankCount)
        {
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "Rank must be 1..7462.");
        }

        return _byRank[rank];
    }

    /// <summary>
    /// A concrete five-card hand of the given class: all spades for flushes and straight flushes,
    /// otherwise suits cycle ♠ ♥ ♦ ♣ by position (so repeated ranks get distinct suits and no flush forms).
    /// </summary>
    public Card[] ExampleHand(int rank)
    {
        var d = Describe(rank);
        bool suited = d.Category is HandCategory.Flush or HandCategory.StraightFlush;
        ReadOnlySpan<byte> ranks = [d.R1, d.R2, d.R3, d.R4, d.R5];
        var cards = new Card[5];
        for (int i = 0; i < 5; i++)
        {
            cards[i] = new Card(ranks[i], suited ? Suit.Spades : (Suit)(i % 4));
        }

        return cards;
    }

    private void Add(Dictionary<int, ushort> table, int product, int rank, HandCategory category,
        int r1, int r2, int r3, int r4, int r5)
    {
        // The legacy "don't overwrite an earlier class" guard.
        if (!table.TryAdd(product, (ushort)rank))
        {
            return;
        }

        if (_byRank[rank].R1 == 0)
        {
            _byRank[rank] = new HandDescriptor(category, (byte)r1, (byte)r2, (byte)r3, (byte)r4, (byte)r5);
        }
    }

    private void BuildNonFlush()
    {
        var p = Primes;

        // FOUR OF A KIND = 11 to 166
        int countI = 0;
        for (int i = 2; i < 15; i++)
        {
            countI++;
            int countJ = 0;
            for (int j = 2; j < 15; j++)
            {
                if (i == j)
                {
                    continue;
                }

                countJ++;
                Add(_nonFlush, p[i] * p[i] * p[i] * p[i] * p[j], 10 + (157 - ((countI - 1) * 12 + countJ)),
                    HandCategory.FourOfAKind, i, i, i, i, j);
            }
        }

        // FULL HOUSE = 167 to 322
        countI = 0;
        for (int i = 2; i < 15; i++)
        {
            countI++;
            int countJ = 0;
            for (int j = 2; j < 15; j++)
            {
                if (i == j)
                {
                    continue;
                }

                countJ++;
                Add(_nonFlush, p[i] * p[i] * p[i] * p[j] * p[j], 166 + (157 - ((countI - 1) * 12 + countJ)),
                    HandCategory.FullHouse, i, i, i, j, j);
            }
        }

        // STRAIGHT = 1600 to 1609 (wheel last)
        for (int i = 1; i < 10; i++)
        {
            int high = 15 - i;
            Add(_nonFlush, StraightProduct(high), i + 1599,
                HandCategory.Straight, high, high - 1, high - 2, high - 3, high - 4);
        }

        Add(_nonFlush, p[14] * p[2] * p[3] * p[4] * p[5], 1609, HandCategory.Straight, 5, 4, 3, 2, 14);

        // THREE OF A KIND = 1610 to 2467
        int trueCount = 0;
        for (int c = 14; c > 1; c--)
        {
            for (int i = 14; i > 2; i--)
            {
                if (i == c)
                {
                    continue;
                }

                for (int j = i - 1; j > 1; j--)
                {
                    int product = p[c] * p[c] * p[c] * p[i] * p[j];
                    if (c == j || _nonFlush.ContainsKey(product))
                    {
                        continue;
                    }

                    trueCount++;
                    Add(_nonFlush, product, 1609 + trueCount, HandCategory.ThreeOfAKind, c, c, c, i, j);
                }
            }
        }

        // TWO PAIR = 2468 to 3325
        trueCount = 0;
        for (int c1 = 14; c1 > 2; c1--)
        {
            for (int c2 = c1 - 1; c2 > 1; c2--)
            {
                for (int i = 14; i > 1; i--)
                {
                    int product = p[c1] * p[c1] * p[c2] * p[c2] * p[i];
                    if (c1 == i || c2 == i || _nonFlush.ContainsKey(product))
                    {
                        continue;
                    }

                    trueCount++;
                    Add(_nonFlush, product, 2467 + trueCount, HandCategory.TwoPair, c1, c1, c2, c2, i);
                }
            }
        }

        // ONE PAIR = 3326 to 6185
        trueCount = 0;
        for (int c = 14; c > 1; c--)
        {
            for (int c1 = 14; c1 > 3; c1--)
            {
                if (c == c1)
                {
                    continue;
                }

                for (int c2 = c1 - 1; c2 > 2; c2--)
                {
                    if (c == c2)
                    {
                        continue;
                    }

                    for (int c3 = c2 - 1; c3 > 1; c3--)
                    {
                        int product = p[c] * p[c] * p[c1] * p[c2] * p[c3];
                        if (c == c3 || _nonFlush.ContainsKey(product))
                        {
                            continue;
                        }

                        trueCount++;
                        Add(_nonFlush, product, 3325 + trueCount, HandCategory.Pair, c, c, c1, c2, c3);
                    }
                }
            }
        }

        // HIGH CARD = 6186 to 7462 (straights are already in the table and skipped)
        AddDistinctRankSets(_nonFlush, 6185, HandCategory.HighCard);
    }

    private void BuildFlush()
    {
        // STRAIGHT FLUSH = 1 to 10 (steel wheel 10)
        for (int i = 1; i < 10; i++)
        {
            int high = 15 - i;
            Add(_flush, StraightProduct(high), i,
                HandCategory.StraightFlush, high, high - 1, high - 2, high - 3, high - 4);
        }

        Add(_flush, Primes[14] * Primes[2] * Primes[3] * Primes[4] * Primes[5], 10,
            HandCategory.StraightFlush, 5, 4, 3, 2, 14);

        // FLUSH = 323 to 1599
        AddDistinctRankSets(_flush, 322, HandCategory.Flush);
    }

    private void AddDistinctRankSets(Dictionary<int, ushort> table, int offset, HandCategory category)
    {
        var p = Primes;
        int trueCount = 0;
        for (int c1 = 14; c1 > 5; c1--)
        {
            for (int c2 = c1 - 1; c2 > 4; c2--)
            {
                for (int c3 = c2 - 1; c3 > 3; c3--)
                {
                    for (int c4 = c3 - 1; c4 > 2; c4--)
                    {
                        for (int c5 = c4 - 1; c5 > 1; c5--)
                        {
                            int product = p[c1] * p[c2] * p[c3] * p[c4] * p[c5];
                            if (table.ContainsKey(product))
                            {
                                continue;
                            }

                            trueCount++;
                            Add(table, product, offset + trueCount, category, c1, c2, c3, c4, c5);
                        }
                    }
                }
            }
        }
    }

    private static int StraightProduct(int high) =>
        Primes[high] * Primes[high - 1] * Primes[high - 2] * Primes[high - 3] * Primes[high - 4];
}
