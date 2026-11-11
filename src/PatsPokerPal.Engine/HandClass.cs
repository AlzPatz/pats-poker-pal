using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace PatsPokerPal.Engine;

/// <summary>The shape of a starting hand class.</summary>
public enum HandClassKind
{
    Pair,
    Suited,
    Offsuit,
}

/// <summary>
/// One of the 169 starting-hand classes ("AA", "AKs", "AKo" ...). <see cref="High"/> and <see cref="Low"/> are
/// ranks 2..14 with High &gt;= Low (equal only for pairs).
/// </summary>
public readonly record struct HandClass
{
    /// <summary>Number of distinct two-card combos over all classes.</summary>
    public const int TotalCombos = 1326;

    public HandClass(int high, int low, HandClassKind kind)
    {
        if (high < Card.MinRank || high > Card.MaxRank)
        {
            throw new ArgumentOutOfRangeException(nameof(high), high, "Rank must be 2..14.");
        }

        if (low < Card.MinRank || low > Card.MaxRank)
        {
            throw new ArgumentOutOfRangeException(nameof(low), low, "Rank must be 2..14.");
        }

        if ((uint)kind > (uint)HandClassKind.Offsuit)
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown kind.");
        }

        if (kind == HandClassKind.Pair ? high != low : high <= low)
        {
            throw new ArgumentException(
                kind == HandClassKind.Pair ? "A pair needs two equal ranks." : "High must be above Low.");
        }

        High = high;
        Low = low;
        Kind = kind;
    }

    public int High { get; }

    public int Low { get; }

    public HandClassKind Kind { get; }

    /// <summary>Concrete card pairs in the class: 6 for a pair, 4 suited, 12 offsuit.</summary>
    public int Combos => Kind switch
    {
        HandClassKind.Pair => 6,
        HandClassKind.Suited => 4,
        _ => 12,
    };

    /// <summary>"AA", "AKs" or "AKo".</summary>
    public string Name => Kind switch
    {
        HandClassKind.Pair => RankText.Letter(High) + RankText.Letter(Low),
        HandClassKind.Suited => RankText.Letter(High) + RankText.Letter(Low) + "s",
        _ => RankText.Letter(High) + RankText.Letter(Low) + "o",
    };

    /// <summary>Position 0..168 in <see cref="All"/>.</summary>
    public int Index => Tables.IndexOf[Key(High, Low, Kind)];

    /// <summary>
    /// The 169 classes: pairs AA..22, then suited, then offsuit, each by High then Low descending.
    /// </summary>
    public static ImmutableArray<HandClass> All => Tables.All;

    /// <summary>
    /// Cell in a 13×13 grid with row/column 0 = Ace … 12 = Two: pairs on the diagonal,
    /// suited above it (row &lt; column), offsuit below it (row &gt; column).
    /// </summary>
    public (int Row, int Column) GridCell => Kind switch
    {
        HandClassKind.Pair => (GridIndex(High), GridIndex(High)),
        HandClassKind.Suited => (GridIndex(High), GridIndex(Low)),
        _ => (GridIndex(Low), GridIndex(High)),
    };

    /// <summary>The class shown in a grid cell (see <see cref="GridCell"/>).</summary>
    public static HandClass FromGrid(int row, int column)
    {
        if ((uint)row > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(row), row, "Row must be 0..12.");
        }

        if ((uint)column > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(column), column, "Column must be 0..12.");
        }

        int rowRank = Card.MaxRank - row;
        int columnRank = Card.MaxRank - column;
        if (row == column)
        {
            return new HandClass(rowRank, rowRank, HandClassKind.Pair);
        }

        return row < column
            ? new HandClass(rowRank, columnRank, HandClassKind.Suited)
            : new HandClass(columnRank, rowRank, HandClassKind.Offsuit);
    }

    /// <summary>The class of two distinct cards.</summary>
    public static HandClass Of(Card a, Card b)
    {
        if (a == b)
        {
            throw new ArgumentException($"The card {a} is used twice.");
        }

        if (a.Rank == b.Rank)
        {
            return new HandClass(a.Rank, a.Rank, HandClassKind.Pair);
        }

        return new HandClass(Math.Max(a.Rank, b.Rank), Math.Min(a.Rank, b.Rank),
            a.Suit == b.Suit ? HandClassKind.Suited : HandClassKind.Offsuit);
    }

    /// <summary>The concrete card pairs of the class (high card first for non-pairs).</summary>
    public IEnumerable<(Card, Card)> Combinations()
    {
        for (int s1 = 0; s1 < 4; s1++)
        {
            for (int s2 = 0; s2 < 4; s2++)
            {
                bool take = Kind switch
                {
                    HandClassKind.Pair => s1 < s2,
                    HandClassKind.Suited => s1 == s2,
                    _ => s1 != s2,
                };

                if (take)
                {
                    yield return (new Card(High, (Suit)s1), new Card(Low, (Suit)s2));
                }
            }
        }
    }

    /// <summary>Parses "AA", "AKs" or "AKo" (ranks case-insensitive, T for ten; s/o required for non-pairs).</summary>
    public static HandClass Parse(string text)
    {
        if (!TryParse(text, out var hand))
        {
            throw new FormatException($"'{text}' is not a hand class (expected e.g. \"AA\", \"AKs\", \"AKo\").");
        }

        return hand;
    }

    public static bool TryParse([NotNullWhen(true)] string? text, out HandClass hand)
    {
        hand = default;
        if (text is null)
        {
            return false;
        }

        text = text.Trim();
        if (text.Length is not (2 or 3))
        {
            return false;
        }

        int a = ParseRank(text[0]);
        int b = ParseRank(text[1]);
        if (a == 0 || b == 0)
        {
            return false;
        }

        if (a == b)
        {
            if (text.Length != 2)
            {
                return false;
            }

            hand = new HandClass(a, a, HandClassKind.Pair);
            return true;
        }

        if (text.Length != 3)
        {
            return false;
        }

        HandClassKind? kind = char.ToLowerInvariant(text[2]) switch
        {
            's' => HandClassKind.Suited,
            'o' => HandClassKind.Offsuit,
            _ => null,
        };

        if (kind is null)
        {
            return false;
        }

        hand = new HandClass(Math.Max(a, b), Math.Min(a, b), kind.Value);
        return true;
    }

    public override string ToString() => Name;

    /// <summary>Rank 2..14 from its letter, or 0.</summary>
    internal static int ParseRank(char c) => char.ToUpperInvariant(c) switch
    {
        'A' => 14,
        'K' => 13,
        'Q' => 12,
        'J' => 11,
        'T' => 10,
        >= '2' and <= '9' and var d => d - '0',
        _ => 0,
    };

    private static int GridIndex(int rank) => Card.MaxRank - rank;

    private static int Key(int high, int low, HandClassKind kind) => ((int)kind * 15 + high) * 15 + low;

    /// <summary>Lazily built tables (kept apart so static initialisation order can't bite).</summary>
    private static class Tables
    {
        public static readonly ImmutableArray<HandClass> All = Build();

        public static readonly int[] IndexOf = BuildIndex();

        private static ImmutableArray<HandClass> Build()
        {
            var list = ImmutableArray.CreateBuilder<HandClass>(169);
            for (int r = Card.MaxRank; r >= Card.MinRank; r--)
            {
                list.Add(new HandClass(r, r, HandClassKind.Pair));
            }

            foreach (var kind in new[] { HandClassKind.Suited, HandClassKind.Offsuit })
            {
                for (int high = Card.MaxRank; high > Card.MinRank; high--)
                {
                    for (int low = high - 1; low >= Card.MinRank; low--)
                    {
                        list.Add(new HandClass(high, low, kind));
                    }
                }
            }

            return list.MoveToImmutable();
        }

        private static int[] BuildIndex()
        {
            var index = new int[3 * 15 * 15];
            Array.Fill(index, -1);
            for (int i = 0; i < All.Length; i++)
            {
                var h = All[i];
                index[Key(h.High, h.Low, h.Kind)] = i;
            }

            return index;
        }
    }
}
