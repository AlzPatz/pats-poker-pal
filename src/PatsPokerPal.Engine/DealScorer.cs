namespace PatsPokerPal.Engine;

/// <summary>Counters for one known seat. All counts are 64-bit (B4).</summary>
internal sealed class SeatTally
{
    public readonly long[] Categories = new long[9];
    public long Win;
    public long Tie;
    public long Lose;
    public double EquitySum;
    public double EquitySumSq;

    public void MergeInto(SeatTally target)
    {
        for (int i = 0; i < Categories.Length; i++)
        {
            target.Categories[i] += Categories[i];
        }

        target.Win += Win;
        target.Tie += Tie;
        target.Lose += Lose;
        target.EquitySum += EquitySum;
        target.EquitySumSq += EquitySumSq;
    }

    public void Reset()
    {
        Array.Clear(Categories);
        Win = Tie = Lose = 0;
        EquitySum = EquitySumSq = 0;
    }
}

/// <summary>Running totals of a simulation. All counts are 64-bit (B4).</summary>
internal sealed class Tally
{
    public long Hands;
    public readonly SeatTally Player = new();
    public readonly SeatTally Second = new();

    /// <summary>Category counts summed over every random opponent.</summary>
    public readonly long[] OpponentCategories = new long[9];

    public long TeamWin;
    public long TeamTie;
    public long TeamLose;
    public double TeamEquitySum;
    public double TeamEquitySumSq;

    public void MergeInto(Tally target)
    {
        target.Hands += Hands;
        Player.MergeInto(target.Player);
        Second.MergeInto(target.Second);
        for (int i = 0; i < OpponentCategories.Length; i++)
        {
            target.OpponentCategories[i] += OpponentCategories[i];
        }

        target.TeamWin += TeamWin;
        target.TeamTie += TeamTie;
        target.TeamLose += TeamLose;
        target.TeamEquitySum += TeamEquitySum;
        target.TeamEquitySumSq += TeamEquitySumSq;
    }

    public void Reset()
    {
        Hands = 0;
        Player.Reset();
        Second.Reset();
        Array.Clear(OpponentCategories);
        TeamWin = TeamTie = TeamLose = 0;
        TeamEquitySum = TeamEquitySumSq = 0;
    }
}

/// <summary>Probability-weighted counters for one known seat (range simulations).</summary>
internal sealed class WeightedSeatTally
{
    public readonly double[] Categories = new double[9];
    public double Win;
    public double Tie;
    public double Lose;
    public double EquitySum;
    public double EquitySumSq;

    public void MergeInto(WeightedSeatTally target)
    {
        for (int i = 0; i < Categories.Length; i++)
        {
            target.Categories[i] += Categories[i];
        }

        target.Win += Win;
        target.Tie += Tie;
        target.Lose += Lose;
        target.EquitySum += EquitySum;
        target.EquitySumSq += EquitySumSq;
    }

    public void Reset()
    {
        Array.Clear(Categories);
        Win = Tie = Lose = 0;
        EquitySum = EquitySumSq = 0;
    }
}

/// <summary>
/// Running totals of a range simulation: every count is weighted by the deal's probability.
/// <see cref="Hands"/> counts deals; <see cref="Weight"/> is their total weight (= Hands in Monte Carlo,
/// 1 after a complete exact enumeration).
/// </summary>
internal sealed class WeightedTally
{
    public long Hands;
    public double Weight;
    public readonly WeightedSeatTally Player = new();
    public readonly WeightedSeatTally Second = new();

    /// <summary>Category weights summed over every random opponent.</summary>
    public readonly double[] OpponentCategories = new double[9];

    public double TeamWin;
    public double TeamTie;
    public double TeamLose;
    public double TeamEquitySum;
    public double TeamEquitySumSq;

    /// <summary>Weight of random-opponent hands that fell back to any two (no range combo available).</summary>
    public double Fallbacks;

    public void MergeInto(WeightedTally target)
    {
        target.Hands += Hands;
        target.Weight += Weight;
        Player.MergeInto(target.Player);
        Second.MergeInto(target.Second);
        for (int i = 0; i < OpponentCategories.Length; i++)
        {
            target.OpponentCategories[i] += OpponentCategories[i];
        }

        target.TeamWin += TeamWin;
        target.TeamTie += TeamTie;
        target.TeamLose += TeamLose;
        target.TeamEquitySum += TeamEquitySum;
        target.TeamEquitySumSq += TeamEquitySumSq;
        target.Fallbacks += Fallbacks;
    }

    public void Reset()
    {
        Hands = 0;
        Weight = 0;
        Player.Reset();
        Second.Reset();
        Array.Clear(OpponentCategories);
        TeamWin = TeamTie = TeamLose = 0;
        TeamEquitySum = TeamEquitySumSq = 0;
        Fallbacks = 0;
    }
}

/// <summary>
/// The one scoring rule for every mode (replaces the four legacy copies and the
/// partner decision tree at <c>frmPPP.cs:2846-2921</c>; fixes B2, B3 and B7).
/// </summary>
internal static class DealScorer
{
    /// <param name="ranks">ranks[0] = player; ranks[1] = second hand when <paramref name="hasSecond"/>;
    /// the rest are random opponents. Lower is better.</param>
    public static void Score(ReadOnlySpan<int> ranks, bool hasSecond, bool isPartner, Tally t)
    {
        t.Hands++;
        int firstOpponent = hasSecond ? 2 : 1;

        t.Player.Categories[(int)HandRanker.Category(ranks[0])]++;
        if (hasSecond)
        {
            t.Second.Categories[(int)HandRanker.Category(ranks[1])]++;
        }

        for (int i = firstOpponent; i < ranks.Length; i++)
        {
            t.OpponentCategories[(int)HandRanker.Category(ranks[i])]++;
        }

        // Alone at the table: no win/tie/lose to count.
        if (!Decide(ranks, hasSecond, out int best, out int atBest, out int oppBest))
        {
            return;
        }

        double playerEquity = ScoreSeat(ranks[0], best, atBest, t.Player);
        if (!hasSecond)
        {
            return;
        }

        double secondEquity = ScoreSeat(ranks[1], best, atBest, t.Second);
        if (!isPartner)
        {
            return;
        }

        switch (TeamResult(ranks, oppBest))
        {
            case Result.Win:
                t.TeamWin++;
                break;
            case Result.Tie:
                t.TeamTie++;
                break;
            default:
                t.TeamLose++;
                break;
        }

        double teamEquity = playerEquity + secondEquity;
        t.TeamEquitySum += teamEquity;
        t.TeamEquitySumSq += teamEquity * teamEquity;
    }

    /// <summary>
    /// The same rule as the integer overload, with every count multiplied by <paramref name="weight"/>
    /// (the deal's probability in a weighted exact enumeration, 1 in Monte Carlo).
    /// </summary>
    public static void Score(ReadOnlySpan<int> ranks, bool hasSecond, bool isPartner, double weight, WeightedTally t)
    {
        t.Hands++;
        t.Weight += weight;
        int firstOpponent = hasSecond ? 2 : 1;

        t.Player.Categories[(int)HandRanker.Category(ranks[0])] += weight;
        if (hasSecond)
        {
            t.Second.Categories[(int)HandRanker.Category(ranks[1])] += weight;
        }

        for (int i = firstOpponent; i < ranks.Length; i++)
        {
            t.OpponentCategories[(int)HandRanker.Category(ranks[i])] += weight;
        }

        if (!Decide(ranks, hasSecond, out int best, out int atBest, out int oppBest))
        {
            return;
        }

        double playerEquity = ScoreSeat(ranks[0], best, atBest, weight, t.Player);
        if (!hasSecond)
        {
            return;
        }

        double secondEquity = ScoreSeat(ranks[1], best, atBest, weight, t.Second);
        if (!isPartner)
        {
            return;
        }

        switch (TeamResult(ranks, oppBest))
        {
            case Result.Win:
                t.TeamWin += weight;
                break;
            case Result.Tie:
                t.TeamTie += weight;
                break;
            default:
                t.TeamLose += weight;
                break;
        }

        double teamEquity = playerEquity + secondEquity;
        t.TeamEquitySum += weight * teamEquity;
        t.TeamEquitySumSq += weight * teamEquity * teamEquity;
    }

    private enum Result
    {
        Win,
        Tie,
        Lose,
    }

    /// <summary>Best rank at the table, how many seats hold it and the best random opponent's rank.
    /// False when the player is alone (no win/tie/lose).</summary>
    private static bool Decide(ReadOnlySpan<int> ranks, bool hasSecond, out int best, out int atBest, out int oppBest)
    {
        oppBest = int.MaxValue;
        for (int i = hasSecond ? 2 : 1; i < ranks.Length; i++)
        {
            if (ranks[i] < oppBest)
            {
                oppBest = ranks[i];
            }
        }

        best = int.MaxValue;
        atBest = 0;
        if (ranks.Length < 2)
        {
            return false;
        }

        foreach (int r in ranks)
        {
            if (r < best)
            {
                best = r;
            }
        }

        foreach (int r in ranks)
        {
            if (r == best)
            {
                atBest++;
            }
        }

        return true;
    }

    private static Result Judge(int rank, int best, int atBest, out double equity)
    {
        if (rank != best)
        {
            equity = 0;
            return Result.Lose;
        }

        if (atBest == 1)
        {
            equity = 1;
            return Result.Win;
        }

        equity = 1.0 / atBest;
        return Result.Tie;
    }

    private static Result TeamResult(ReadOnlySpan<int> ranks, int oppBest)
    {
        int teamBest = Math.Min(ranks[0], ranks[1]);
        return teamBest < oppBest ? Result.Win : teamBest == oppBest ? Result.Tie : Result.Lose;
    }

    private static double ScoreSeat(int rank, int best, int atBest, SeatTally seat)
    {
        switch (Judge(rank, best, atBest, out double equity))
        {
            case Result.Win:
                seat.Win++;
                break;
            case Result.Tie:
                seat.Tie++;
                break;
            default:
                seat.Lose++;
                break;
        }

        seat.EquitySum += equity;
        seat.EquitySumSq += equity * equity;
        return equity;
    }

    private static double ScoreSeat(int rank, int best, int atBest, double weight, WeightedSeatTally seat)
    {
        switch (Judge(rank, best, atBest, out double equity))
        {
            case Result.Win:
                seat.Win += weight;
                break;
            case Result.Tie:
                seat.Tie += weight;
                break;
            default:
                seat.Lose += weight;
                break;
        }

        seat.EquitySum += weight * equity;
        seat.EquitySumSq += weight * equity * equity;
        return equity;
    }
}
