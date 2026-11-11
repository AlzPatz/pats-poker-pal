namespace PatsPokerPal.Engine;

/// <summary>Win/tie/lose and equity as percentages, with a 95% margin on equity (0 when exact).</summary>
public sealed record OutcomeStats(
    double WinPercent,
    double TiePercent,
    double LosePercent,
    double EquityPercent,
    double EquityMarginPercent);

/// <summary>
/// Percent of each hand category (indexed by <see cref="HandCategory"/>). <see cref="MostLikely"/> lists every
/// category sharing the highest percentage (several on an exact tie, none before any hand is counted);
/// there is no sentinel percentage (B6).
/// </summary>
public sealed record CategoryDistribution(
    IReadOnlyList<double> Percent,
    IReadOnlyList<HandCategory> MostLikely,
    double MostLikelyPercent);

/// <summary>A seat's final hand when it has no unknown cards.</summary>
public sealed record HandIdentity(int Rank, HandCategory Category, string Name);

/// <summary>Results for a known seat. <see cref="Outcome"/> is null when there is nobody to play against.</summary>
public sealed record SeatResult(CategoryDistribution Categories, OutcomeStats? Outcome, HandIdentity? ExactHand);

/// <summary>An immutable copy of the results so far.</summary>
public sealed record OddsSnapshot(
    long Hands,
    double HandsPerSecond,
    bool IsExact,
    bool IsComplete,
    SimulationMode Mode,
    SeatResult Player,
    SeatResult? SecondHand,
    CategoryDistribution? Opponents,
    OutcomeStats? Team)
{
    /// <summary>Dual run only: the "vs any two cards" result (null otherwise, and inside nested snapshots).</summary>
    public OddsSnapshot? AnyTwo { get; init; }

    /// <summary>Dual run only: the "vs their range + bluffs" result. The top-level fields mirror it.</summary>
    public OddsSnapshot? VsRange { get; init; }

    /// <summary>Percent of random-opponent hands that fell back to any two because no combo of the range was
    /// left after dead cards (probability-weighted when exact). 0 without a range.</summary>
    public double RangeFallbackPercent { get; init; }

    /// <summary>The number of distinct deals the run enumerates when exact (<see cref="Hands"/> reaches it on
    /// completion), or a value above the exact limit otherwise.</summary>
    public long DealCount { get; init; }

    internal static CategoryDistribution Distribution(double[] counts, double denominator)
    {
        var percent = new double[counts.Length];
        var mostLikely = new List<HandCategory>();
        if (denominator <= 0)
        {
            return new CategoryDistribution(percent, mostLikely, 0);
        }

        double max = counts.Max();
        for (int i = 0; i < counts.Length; i++)
        {
            percent[i] = counts[i] * 100.0 / denominator;
            if (counts[i] == max)
            {
                mostLikely.Add((HandCategory)i);
            }
        }

        return new CategoryDistribution(percent, mostLikely, max * 100.0 / denominator);
    }

    /// <summary>Weighted outcome: percentages divide by <paramref name="weight"/>; the margin uses
    /// <paramref name="hands"/> deals as the sample size (0 when exact).</summary>
    internal static OutcomeStats Outcome(long hands, double weight, double win, double tie, double lose,
        double equitySum, double equitySumSq, bool isExact)
    {
        if (hands <= 0 || weight <= 0)
        {
            return new OutcomeStats(0, 0, 0, 0, 0);
        }

        double mean = equitySum / weight;
        double variance = Math.Max(0, equitySumSq / weight - mean * mean);
        double margin = isExact ? 0 : 196.0 * Math.Sqrt(variance / hands);
        return new OutcomeStats(win * 100.0 / weight, tie * 100.0 / weight, lose * 100.0 / weight, mean * 100.0, margin);
    }

    internal static CategoryDistribution Distribution(long[] counts, long denominator)
    {
        var percent = new double[counts.Length];
        var mostLikely = new List<HandCategory>();
        if (denominator <= 0)
        {
            return new CategoryDistribution(percent, mostLikely, 0);
        }

        long max = counts.Max();
        for (int i = 0; i < counts.Length; i++)
        {
            percent[i] = counts[i] * 100.0 / denominator;
            if (counts[i] == max)
            {
                mostLikely.Add((HandCategory)i);
            }
        }

        return new CategoryDistribution(percent, mostLikely, max * 100.0 / denominator);
    }

    internal static OutcomeStats Outcome(long hands, long win, long tie, long lose,
        double equitySum, double equitySumSq, bool isExact)
    {
        if (hands <= 0)
        {
            return new OutcomeStats(0, 0, 0, 0, 0);
        }

        double n = hands;
        double mean = equitySum / n;
        double variance = Math.Max(0, equitySumSq / n - mean * mean);
        double margin = isExact ? 0 : 196.0 * Math.Sqrt(variance / n);
        return new OutcomeStats(win * 100.0 / n, tie * 100.0 / n, lose * 100.0 / n, mean * 100.0, margin);
    }
}
