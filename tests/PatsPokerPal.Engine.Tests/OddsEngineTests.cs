using PatsPokerPal.Engine;

namespace PatsPokerPal.Engine.Tests;

public class OddsEngineTests
{
    private static readonly HandRanker Ranker = HandRanker.Shared;

    private static SimulationSetup Setup(string player = "", string second = "", bool partner = false,
        int opponents = 0, string board = "") => new()
    {
        PlayerHole = Card.ParseMany(player),
        SecondHole = Card.ParseMany(second),
        IsPartner = partner,
        RandomOpponents = opponents,
        Board = Card.ParseMany(board),
    };

    private static async Task<OddsSnapshot> RunToEnd(OddsEngine engine, long? maxHands = null)
    {
        engine.Start(maxHands);
        await engine.Completion;
        return engine.Snapshot();
    }

    [Fact]
    public async Task Flop_heads_up_is_exact_and_matches_brute_force()
    {
        var player = Card.ParseMany("Ah Kh");
        var second = Card.ParseMany("Qs Qd");
        var board = Card.ParseMany("2c 7d 9h");

        // Brute force written here: every turn/river pair.
        var pool = Deck.Remaining([.. player, .. second, .. board]);
        long deals = 0, win = 0, tie = 0, lose = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            for (int j = i + 1; j < pool.Length; j++)
            {
                Card[] full = [.. board, pool[i], pool[j]];
                int p = Ranker.Evaluate7([.. player, .. full]);
                int s = Ranker.Evaluate7([.. second, .. full]);
                deals++;
                if (p < s)
                {
                    win++;
                }
                else if (p == s)
                {
                    tie++;
                }
                else
                {
                    lose++;
                }
            }
        }

        Assert.Equal(990, deals);
        double equity = (win + tie * 0.5) * 100.0 / deals;

        using var engine = new OddsEngine(Setup("Ah Kh", "Qs Qd", board: "2c 7d 9h"));
        Assert.True(engine.IsExact);
        Assert.Equal(990, engine.DealCount);

        var snap = await RunToEnd(engine);
        Assert.Equal(990, snap.Hands);
        Assert.True(snap.IsExact);
        Assert.True(snap.IsComplete);
        Assert.Equal(SimulationMode.HeadsUp, snap.Mode);

        var outcome = snap.Player.Outcome!;
        Assert.Equal(win * 100.0 / deals, outcome.WinPercent, 1e-9);
        Assert.Equal(tie * 100.0 / deals, outcome.TiePercent, 1e-9);
        Assert.Equal(lose * 100.0 / deals, outcome.LosePercent, 1e-9);
        Assert.Equal(equity, outcome.EquityPercent, 1e-9);
        Assert.Equal(0, outcome.EquityMarginPercent);

        var secondOutcome = snap.SecondHand!.Outcome!;
        Assert.Equal(lose * 100.0 / deals, secondOutcome.WinPercent, 1e-9);
        Assert.Equal(100 - equity, secondOutcome.EquityPercent, 1e-9);
        Assert.Null(snap.Player.ExactHand);
    }

    [Fact]
    public async Task River_is_exact_and_names_the_hands()
    {
        using var engine = new OddsEngine(Setup("Ah Kh", "Qs Qd", board: "2c 7d 9h Js Kd"));
        Assert.True(engine.IsExact);
        Assert.Equal(1, engine.DealCount);

        var snap = await RunToEnd(engine);
        Assert.True(snap.IsComplete);
        Assert.Equal(1, snap.Hands);
        Assert.Equal(0, snap.Player.Outcome!.EquityMarginPercent);
        Assert.NotNull(snap.Player.ExactHand);
        Assert.Equal("Pair of Kings (A J 9 kickers)", snap.Player.ExactHand!.Name);
        Assert.Equal(HandCategory.Pair, snap.Player.ExactHand.Category);
        Assert.Equal("Pair of Queens (K J 9 kickers)", snap.SecondHand!.ExactHand!.Name);
        Assert.Equal(100, snap.Player.Outcome.WinPercent);
    }

    [Fact]
    public async Task River_with_random_opponents_is_exact()
    {
        using var engine = new OddsEngine(Setup("Ah Kh", opponents: 2, board: "2c 7d 9h Js Kd"));
        Assert.True(engine.IsExact);
        Assert.Equal(990L * 903, engine.DealCount); // C(45,2) * C(43,2), opponents as ordered groups

        var snap = await RunToEnd(engine);
        Assert.True(snap.IsComplete);
        Assert.Equal(engine.DealCount, snap.Hands);
        Assert.Equal(0, snap.Player.Outcome!.EquityMarginPercent);
        Assert.NotNull(snap.Player.ExactHand);
        Assert.NotNull(snap.Opponents);
    }

    [Fact]
    public async Task Turn_is_exact_and_finishes_on_its_own()
    {
        using var engine = new OddsEngine(Setup("Ah Kh", opponents: 1, board: "2c 7d 9h Js"));
        Assert.True(engine.IsExact);
        Assert.Equal(46L * 990, engine.DealCount); // river card, then C(45,2) opponent holes

        var snap = await RunToEnd(engine);
        Assert.True(snap.IsComplete);
        Assert.Equal(engine.DealCount, snap.Hands);
        Assert.Equal(0, snap.Player.Outcome!.EquityMarginPercent);
        Assert.Null(snap.Player.ExactHand);
        AssertSumsTo100(snap.Player.Outcome);
    }

    [Fact]
    public async Task Aces_against_one_random_hand_preflop_is_about_85_point_2_percent()
    {
        using var engine = new OddsEngine(Setup("As Ah", opponents: 1), seed: 42, workerCount: 1);
        Assert.False(engine.IsExact);

        var snap = await RunToEnd(engine, maxHands: 200_000);
        Assert.True(snap.Hands >= 200_000);
        Assert.False(snap.IsExact);
        Assert.True(snap.IsComplete);
        Assert.InRange(snap.Player.Outcome!.EquityPercent, 84.7, 85.7);
        Assert.True(snap.Player.Outcome.EquityMarginPercent > 0);
        AssertSumsTo100(snap.Player.Outcome);

        double opponentTotal = snap.Opponents!.Percent.Sum();
        Assert.Equal(100, opponentTotal, 1e-9);
    }

    [Fact]
    public async Task Seeded_single_worker_runs_repeat_exactly()
    {
        async Task<OddsSnapshot> Run()
        {
            using var engine = new OddsEngine(Setup("Ah Kh", opponents: 2, board: "2c 7d 9h"), seed: 1234, workerCount: 1);
            Assert.False(engine.IsExact);
            return await RunToEnd(engine, maxHands: 50_000);
        }

        var a = await Run();
        var b = await Run();
        Assert.Equal(a.Hands, b.Hands);
        Assert.Equal(a.Player.Outcome!.WinPercent, b.Player.Outcome!.WinPercent);
        Assert.Equal(a.Player.Outcome.TiePercent, b.Player.Outcome.TiePercent);
        Assert.Equal(a.Player.Outcome.LosePercent, b.Player.Outcome.LosePercent);
        Assert.Equal(a.Player.Outcome.EquityPercent, b.Player.Outcome.EquityPercent);
        Assert.Equal(a.Player.Categories.Percent, b.Player.Categories.Percent);
        Assert.Equal(a.Opponents!.Percent, b.Opponents!.Percent);
    }

    [Fact]
    public async Task Suited_ace_king_against_queens_preflop_is_exact_and_about_46_percent()
    {
        using var engine = new OddsEngine(Setup("Ah Kh", "Qs Qd"));
        Assert.Equal(1_712_304, engine.DealCount);
        Assert.True(engine.IsExact);

        var snap = await RunToEnd(engine);
        Assert.True(snap.IsComplete);
        Assert.Equal(1_712_304, snap.Hands);
        Assert.InRange(snap.Player.Outcome!.EquityPercent, 45.5, 46.5);
        Assert.Equal(0, snap.Player.Outcome.EquityMarginPercent);
        Assert.Equal(100, snap.Player.Outcome.EquityPercent + snap.SecondHand!.Outcome!.EquityPercent, 1e-6);
    }

    [Fact]
    public async Task Partner_run_sums_to_100_for_every_seat_and_the_team()
    {
        using var engine = new OddsEngine(Setup("Ah Kh", "Qs Qd", partner: true, opponents: 2, board: "2c 7d 9h"), seed: 7);
        Assert.False(engine.IsExact);

        var snap = await RunToEnd(engine, maxHands: 40_000);
        Assert.Equal(SimulationMode.Partner, snap.Mode);
        Assert.True(snap.Hands >= 40_000);
        AssertSumsTo100(snap.Player.Outcome!);
        AssertSumsTo100(snap.SecondHand!.Outcome!);
        AssertSumsTo100(snap.Team!);
        Assert.InRange(snap.Team.EquityPercent, snap.Player.Outcome!.EquityPercent, 100);
    }

    [Fact]
    public async Task Monte_carlo_runs_until_stopped()
    {
        using var engine = new OddsEngine(Setup(opponents: 3), seed: 3, workerCount: 2);
        Assert.False(engine.IsExact);
        engine.Start();
        while (engine.Snapshot().Hands == 0)
        {
            await Task.Delay(10);
        }

        engine.Stop();
        await engine.Completion;
        var snap = engine.Snapshot();
        Assert.False(snap.IsComplete);
        Assert.True(snap.Hands > 0);
        Assert.Equal(snap.Hands, engine.Snapshot().Hands);
        AssertSumsTo100(snap.Player.Outcome!);
    }

    [Fact]
    public async Task No_opponent_mode_reports_categories_only()
    {
        using var engine = new OddsEngine(Setup("Ah Kh", board: "2c 7d 9h"));
        var snap = await RunToEnd(engine);
        Assert.Equal(SimulationMode.NoOpponent, snap.Mode);
        Assert.Null(snap.Player.Outcome);
        Assert.Null(snap.Opponents);
        Assert.Equal(100, snap.Player.Categories.Percent.Sum(), 1e-9);

        var dist = snap.Player.Categories;
        var top = Assert.Single(dist.MostLikely);
        Assert.Equal(dist.Percent.Max(), dist.Percent[(int)top]);
        Assert.Equal(dist.Percent[(int)top], dist.MostLikelyPercent);
    }

    [Fact]
    public void Most_likely_lists_tied_categories_without_a_sentinel()
    {
        var counts = new long[9];
        counts[(int)HandCategory.Pair] = 1;
        counts[(int)HandCategory.HighCard] = 1;
        var dist = OddsSnapshot.Distribution(counts, 2);
        Assert.Equal(2, dist.MostLikely.Count);
        Assert.Equal(HandCategory.Pair, dist.MostLikely[0]);
        Assert.Equal(HandCategory.HighCard, dist.MostLikely[1]);
        Assert.Equal(50, dist.MostLikelyPercent);

        var empty = OddsSnapshot.Distribution(new long[9], 0);
        Assert.Empty(empty.MostLikely);
        Assert.Equal(0, empty.MostLikelyPercent);
    }

    internal static void AssertSumsTo100(OutcomeStats outcome) =>
        Assert.Equal(100, outcome.WinPercent + outcome.TiePercent + outcome.LosePercent, 1e-9);
}
