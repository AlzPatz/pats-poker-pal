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

        int oppBest = int.MaxValue;
        for (int i = firstOpponent; i < ranks.Length; i++)
        {
            t.OpponentCategories[(int)HandRanker.Category(ranks[i])]++;
            if (ranks[i] < oppBest)
            {
                oppBest = ranks[i];
            }
        }

        // Alone at the table: no win/tie/lose to count.
        if (ranks.Length < 2)
        {
            return;
        }

        int best = int.MaxValue;
        foreach (int r in ranks)
        {
            if (r < best)
            {
                best = r;
            }
        }

        int atBest = 0;
        foreach (int r in ranks)
        {
            if (r == best)
            {
                atBest++;
            }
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

        int teamBest = Math.Min(ranks[0], ranks[1]);
        if (teamBest < oppBest)
        {
            t.TeamWin++;
        }
        else if (teamBest == oppBest)
        {
            t.TeamTie++;
        }
        else
        {
            t.TeamLose++;
        }

        double teamEquity = playerEquity + secondEquity;
        t.TeamEquitySum += teamEquity;
        t.TeamEquitySumSq += teamEquity * teamEquity;
    }

    private static double ScoreSeat(int rank, int best, int atBest, SeatTally seat)
    {
        double equity;
        if (rank != best)
        {
            seat.Lose++;
            equity = 0;
        }
        else if (atBest == 1)
        {
            seat.Win++;
            equity = 1;
        }
        else
        {
            seat.Tie++;
            equity = 1.0 / atBest;
        }

        seat.EquitySum += equity;
        seat.EquitySumSq += equity * equity;
        return equity;
    }
}
