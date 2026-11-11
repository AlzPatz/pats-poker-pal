using PatsPokerPal.Engine;

namespace PatsPokerPal.Engine.Tests;

public class RangeEngineTests
{
    private const string MockTight = "77+ ATs+ KTs+ QJs AJo+ KQo";

    private static readonly HandRanker Ranker = HandRanker.Shared;

    private static SimulationSetup Setup(string player = "", string second = "", int opponents = 0,
        string board = "", Range? range = null, int bluff = 0) => new()
    {
        PlayerHole = Card.ParseMany(player),
        SecondHole = Card.ParseMany(second),
        RandomOpponents = opponents,
        Board = Card.ParseMany(board),
        OpponentRange = range,
        BluffPercent = bluff,
    };

    private static async Task<OddsSnapshot> RunToEnd(OddsEngine engine, long? maxHands = null)
    {
        engine.Start(maxHands);
        await engine.Completion;
        return engine.Snapshot();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Bluff_outside_zero_to_100_is_rejected(int bluff)
    {
        Assert.NotNull(Setup("Ah Kh", opponents: 1, bluff: bluff).Validate());
        Assert.Throws<ArgumentException>(() => new OddsEngine(Setup("Ah Kh", opponents: 1, bluff: bluff)));
    }

    [Fact]
    public void Range_setup_validation_and_has_opponent_range()
    {
        var tight = Range.Preset("Tight 10%");
        Assert.NotNull(Setup("Ah Kh", opponents: 1, range: Range.Empty).Validate());
        Assert.Null(Setup("Ah Kh", opponents: 1, range: tight, bluff: 0).Validate());
        Assert.Null(Setup("Ah Kh", opponents: 1, range: tight, bluff: 100).Validate());

        Assert.False(Setup("Ah Kh", "Qs Qd", range: tight, bluff: 25).HasOpponentRange); // heads-up
        Assert.False(Setup("Ah Kh", range: tight).HasOpponentRange); // nobody random
        Assert.False(Setup("Ah Kh", opponents: 1, range: Range.AnyTwo).HasOpponentRange);
        Assert.False(Setup("Ah Kh", opponents: 1).HasOpponentRange);
        Assert.True(Setup("Ah Kh", opponents: 1, range: tight).HasOpponentRange);

        using var headsUp = new OddsEngine(Setup("Ah Kh", "Qs Qd", board: "2c 7d 9h", range: tight, bluff: 25));
        Assert.False(headsUp.IsDual);
        using var anyTwo = new OddsEngine(Setup("Ah Kh", opponents: 1, board: "2c 7d 9h Js", range: Range.AnyTwo));
        Assert.False(anyTwo.IsDual);
    }

    [Fact]
    public void Dealer_with_no_bluff_deals_only_range_combos()
    {
        var range = Range.Preset("Tight 10%");
        var pool = Deck.Remaining(Card.ParseMany("Ah Jd"));
        var dealer = new RangeDealer(pool, range, 0, leadCards: 5, opponents: 1, new Random(101));
        int outside = 0;
        for (int deal = 0; deal < 100_000; deal++)
        {
            var drawn = dealer.Deal(out int fallbacks);
            Assert.Equal(0, fallbacks);
            if (!range.Contains(HandClass.Of(drawn[5], drawn[6])))
            {
                outside++;
            }
        }

        Assert.Equal(0, outside);
        Assert.Equal(0, dealer.Fallbacks);
    }

    [Fact]
    public void Dealer_bluff_share_matches_the_out_of_range_share()
    {
        var range = Range.Preset("Tight 10%");
        var dead = Card.ParseMany("Ah Jd");
        var pool = Deck.Remaining(dead);
        int available = AvailableCombos(range, dead);
        Assert.Equal(available, new RangeDealer(pool, range, 0, 0, 1, new Random(1)).AvailableCombos);
        double expected = 0.5 * (1 - available / 1225.0); // C(50,2) = 1225 free pairs

        var dealer = new RangeDealer(pool, range, 0.5, leadCards: 0, opponents: 1, new Random(202));
        const int deals = 100_000;
        int outside = 0;
        for (int deal = 0; deal < deals; deal++)
        {
            var drawn = dealer.Deal(out _);
            if (!range.Contains(HandClass.Of(drawn[0], drawn[1])))
            {
                outside++;
            }
        }

        // Binomial sd at 100k deals is about 0.0016; 0.01 is over 6 sd.
        Assert.InRange(outside / (double)deals, expected - 0.01, expected + 0.01);
        Assert.Equal(0, dealer.Fallbacks);
    }

    [Fact]
    public void Dealer_with_two_opponents_never_repeats_a_card()
    {
        var range = Range.Preset("Tight 10%");
        var pool = Deck.Remaining(Card.ParseMany("Ah Jd"));
        var dealer = new RangeDealer(pool, range, 0, leadCards: 5, opponents: 2, new Random(303));
        var seen = new bool[52];
        for (int deal = 0; deal < 100_000; deal++)
        {
            var drawn = dealer.Deal(out _);
            Assert.Equal(9, drawn.Length);
            Array.Clear(seen);
            seen[Card.Parse("Ah").Index] = true;
            seen[Card.Parse("Jd").Index] = true;
            foreach (var card in drawn)
            {
                Assert.False(seen[card.Index], $"{card} dealt twice");
                seen[card.Index] = true;
            }

            Assert.True(range.Contains(HandClass.Of(drawn[5], drawn[6])));
            Assert.True(range.Contains(HandClass.Of(drawn[7], drawn[8])));
        }

        Assert.Equal(0, dealer.Fallbacks);
    }

    [Fact]
    public async Task Range_makes_a_dual_engine_with_both_results()
    {
        using var engine = new OddsEngine(
            Setup("Ah Jd", opponents: 1, range: Range.Preset("Tight 10%"), bluff: 25), seed: 5, workerCount: 2);
        Assert.True(engine.IsDual);
        Assert.False(engine.IsExact);

        var snap = await RunToEnd(engine, maxHands: 400_000);
        Assert.NotNull(snap.AnyTwo);
        Assert.NotNull(snap.VsRange);
        Assert.Null(snap.AnyTwo!.AnyTwo);
        Assert.Null(snap.AnyTwo.VsRange);
        Assert.Null(snap.VsRange!.AnyTwo);
        Assert.Null(snap.VsRange.VsRange);
        Assert.True(snap.IsComplete);
        Assert.True(snap.AnyTwo.Hands >= 400_000);
        Assert.True(snap.VsRange.Hands >= 400_000);

        // The headline is the vs-range result.
        Assert.Equal(snap.VsRange.Hands, snap.Hands);
        Assert.Equal(snap.VsRange.Player.Outcome!.EquityPercent, snap.Player.Outcome!.EquityPercent);
        Assert.Equal(snap.VsRange.Player.Outcome.WinPercent, snap.Player.Outcome.WinPercent);
        Assert.Equal(snap.VsRange.Player.Outcome.EquityMarginPercent, snap.Player.Outcome.EquityMarginPercent);
        Assert.Equal(snap.VsRange.IsExact, snap.IsExact);
        Assert.Equal(0, snap.RangeFallbackPercent);
        OddsEngineTests.AssertSumsTo100(snap.AnyTwo.Player.Outcome!);
        OddsEngineTests.AssertSumsTo100(snap.VsRange.Player.Outcome);
        Assert.Equal(100, snap.VsRange.Opponents!.Percent.Sum(), 1e-9);
        Assert.True(snap.VsRange.Player.Outcome.EquityMarginPercent > 0);
    }

    [Fact]
    public async Task No_range_is_a_single_simulation()
    {
        using var engine = new OddsEngine(Setup("Ah Kh", opponents: 1, board: "2c 7d 9h Js"));
        Assert.False(engine.IsDual);
        var snap = await RunToEnd(engine);
        Assert.Null(snap.AnyTwo);
        Assert.Null(snap.VsRange);
        Assert.Equal(0, snap.RangeFallbackPercent);
        Assert.Equal(46L * 990, snap.Hands);
    }

    [Theory]
    [InlineData(25)]
    [InlineData(0)]
    public async Task River_with_a_range_is_exact_and_matches_weighted_brute_force(int bluff)
    {
        const string player = "Ah Kh";
        const string board = "2c 7d 9h Js Kd";
        var range = Range.Parse("QQ+ AQs+ AKo");
        double b = bluff / 100.0;

        // Brute force written here: every opponent pair with P = b / C(45,2) + (1 - b) [in range] / r.
        var hole = Card.ParseMany(player);
        var cards = Card.ParseMany(board);
        var known = hole.Concat(cards).ToArray();
        var pool = Deck.Remaining(known);
        Assert.Equal(45, pool.Length);
        var inRange = AvailableKeys(range, known);
        int r = inRange.Count;
        Assert.Equal(19, r);
        double pairs = 990;
        int mine = Rank(hole[0], hole[1], cards);
        double win = 0, tie = 0, lose = 0, total = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            for (int j = i + 1; j < pool.Length; j++)
            {
                double weight = b / pairs + (inRange.Contains(Key(pool[i], pool[j])) ? (1 - b) / r : 0);
                total += weight;
                int theirs = Rank(pool[i], pool[j], cards);
                if (mine < theirs)
                {
                    win += weight;
                }
                else if (mine == theirs)
                {
                    tie += weight;
                }
                else
                {
                    lose += weight;
                }
            }
        }

        Assert.Equal(1, total, 1e-12);

        using var engine = new OddsEngine(Setup(player, opponents: 1, board: board, range: range, bluff: bluff));
        Assert.True(engine.IsDual);
        Assert.True(engine.IsExact);
        Assert.Equal(990, engine.DealCount); // the any-two count; the bluff-free range count is r = 19

        var snap = await RunToEnd(engine);
        var vs = snap.VsRange!;
        Assert.True(snap.IsComplete);
        Assert.True(vs.IsExact);
        Assert.True(vs.IsComplete);
        Assert.Equal(bluff == 0 ? r : 990, vs.Hands);
        var outcome = vs.Player.Outcome!;
        Assert.Equal(0, outcome.EquityMarginPercent);
        Assert.Equal(win * 100, outcome.WinPercent, 1e-9);
        Assert.Equal(tie * 100, outcome.TiePercent, 1e-9);
        Assert.Equal(lose * 100, outcome.LosePercent, 1e-9);
        Assert.Equal((win + tie / 2) * 100, outcome.EquityPercent, 1e-9);
        Assert.Equal(0, snap.RangeFallbackPercent);
        Assert.Equal(0, snap.AnyTwo!.Player.Outcome!.EquityMarginPercent);
    }

    [Fact]
    public async Task Turn_with_a_range_and_two_opponents_is_exact_and_matches_brute_force()
    {
        const string player = "Ah Kh";
        const string board = "2c 7d 9h Js";
        var range = Range.Parse("JJ+ AKs");

        // Brute force: every river card (1/46), every free combo for opponent 1 (1/r1),
        // every combo still free for opponent 2 (1/r2).
        var hole = Card.ParseMany(player);
        var turn = Card.ParseMany(board);
        var pool = Deck.Remaining(hole.Concat(turn).ToArray());
        double win = 0, tie = 0, lose = 0, equity = 0, total = 0;
        long leaves = 0;
        foreach (var river in pool)
        {
            var cards = turn.Append(river).ToArray();
            var dead = hole.Concat(cards).Select(c => c.Index).ToHashSet();
            var first = range.Combinations().Where(c => Free(c, dead)).ToList();
            Assert.NotEmpty(first);
            int mine = Rank(hole[0], hole[1], cards);
            foreach (var c1 in first)
            {
                var second = first.Where(c => Free(c, new HashSet<int> { c1.Item1.Index, c1.Item2.Index })).ToList();
                Assert.NotEmpty(second);
                int rank1 = Rank(c1.Item1, c1.Item2, cards);
                foreach (var c2 in second)
                {
                    double weight = 1.0 / pool.Length / first.Count / second.Count;
                    total += weight;
                    leaves++;
                    int rank2 = Rank(c2.Item1, c2.Item2, cards);
                    int best = Math.Min(mine, Math.Min(rank1, rank2));
                    int atBest = (mine == best ? 1 : 0) + (rank1 == best ? 1 : 0) + (rank2 == best ? 1 : 0);
                    if (mine != best)
                    {
                        lose += weight;
                    }
                    else if (atBest == 1)
                    {
                        win += weight;
                        equity += weight;
                    }
                    else
                    {
                        tie += weight;
                        equity += weight / atBest;
                    }
                }
            }
        }

        Assert.Equal(1, total, 1e-12);

        using var engine = new OddsEngine(
            Setup(player, opponents: 2, board: board, range: range, bluff: 0), seed: 9, workerCount: 2);
        Assert.True(engine.IsDual);

        // Any two here is C(46,1)·C(45,2)·C(43,2) = 41,122,620 deals: Monte Carlo. The dual DealCount is the larger
        // count, so the engine as a whole is not exact, while the range simulation enumerates exactly.
        Assert.Equal(46L * 990 * 903, engine.DealCount);
        Assert.False(engine.IsExact);

        var snap = await RunToEnd(engine, maxHands: 400_000);
        var vs = snap.VsRange!;
        Assert.True(vs.IsExact);
        Assert.True(snap.IsExact);
        Assert.True(vs.IsComplete);
        Assert.True(snap.IsComplete);
        Assert.False(snap.AnyTwo!.IsExact);
        Assert.Equal(leaves, vs.Hands);
        var outcome = vs.Player.Outcome!;
        Assert.Equal(0, outcome.EquityMarginPercent);
        Assert.Equal(win * 100, outcome.WinPercent, 1e-9);
        Assert.Equal(tie * 100, outcome.TiePercent, 1e-9);
        Assert.Equal(lose * 100, outcome.LosePercent, 1e-9);
        Assert.Equal(equity * 100, outcome.EquityPercent, 1e-9);
        Assert.Equal(0, snap.RangeFallbackPercent);
    }

    [Fact]
    public async Task Exact_full_bluff_equals_any_two()
    {
        using var engine = new OddsEngine(
            Setup("Ah Kh", opponents: 1, board: "2c 7d 9h Js", range: Range.Parse("AA"), bluff: 100));
        Assert.True(engine.IsDual);
        Assert.True(engine.IsExact);
        Assert.Equal(46L * 990, engine.DealCount);

        var snap = await RunToEnd(engine);
        Assert.True(snap.IsComplete);
        var any = snap.AnyTwo!.Player.Outcome!;
        var vs = snap.VsRange!.Player.Outcome!;
        Assert.Equal(any.WinPercent, vs.WinPercent, 1e-9);
        Assert.Equal(any.TiePercent, vs.TiePercent, 1e-9);
        Assert.Equal(any.LosePercent, vs.LosePercent, 1e-9);
        Assert.Equal(any.EquityPercent, vs.EquityPercent, 1e-9);
        Assert.Equal(snap.AnyTwo.Hands, snap.VsRange.Hands);
    }

    [Fact]
    public async Task Monte_carlo_full_bluff_matches_any_two_within_margin()
    {
        using var engine = new OddsEngine(
            Setup("Ah Jd", opponents: 1, range: Range.Preset("Tight 10%"), bluff: 100), seed: 21, workerCount: 2);
        Assert.True(engine.IsDual);
        Assert.False(engine.IsExact);

        var snap = await RunToEnd(engine, maxHands: 400_000);
        var any = snap.AnyTwo!.Player.Outcome!;
        var vs = snap.VsRange!.Player.Outcome!;
        Assert.True(snap.AnyTwo.Hands >= 400_000);
        Assert.True(snap.VsRange.Hands >= 400_000);
        double allowed = 2 * Math.Sqrt(any.EquityMarginPercent * any.EquityMarginPercent
            + vs.EquityMarginPercent * vs.EquityMarginPercent);
        Assert.True(Math.Abs(any.EquityPercent - vs.EquityPercent) <= allowed,
            $"any two {any.EquityPercent:F3} vs full bluff {vs.EquityPercent:F3}, allowed {allowed:F3}");
    }

    [Fact]
    public async Task Blocked_range_falls_back_to_any_two_exactly()
    {
        using var engine = new OddsEngine(
            Setup("Ah Ad", opponents: 1, board: "As Ac 7d 8c 9s", range: Range.Parse("AA"), bluff: 0));
        Assert.True(engine.IsDual);
        Assert.True(engine.IsExact);
        Assert.Equal(990, engine.DealCount);

        var snap = await RunToEnd(engine);
        Assert.True(snap.IsComplete);
        Assert.Equal(100, snap.RangeFallbackPercent, 1e-9);
        Assert.Equal(990, snap.VsRange!.Hands);
        Assert.Equal(snap.AnyTwo!.Player.Outcome!.EquityPercent, snap.VsRange.Player.Outcome!.EquityPercent, 1e-9);
        Assert.Equal(snap.AnyTwo.Player.Outcome.WinPercent, snap.VsRange.Player.Outcome.WinPercent, 1e-9);
    }

    [Fact]
    public async Task Blocked_range_in_monte_carlo_counts_fallbacks_and_finishes()
    {
        using var engine = new OddsEngine(
            Setup("Ah Ad", opponents: 2, board: "As Ac 7d", range: Range.Parse("AA"), bluff: 0), seed: 33, workerCount: 2);
        Assert.True(engine.IsDual);
        Assert.False(engine.IsExact);

        var snap = await RunToEnd(engine, maxHands: 400_000);
        Assert.True(snap.IsComplete);
        Assert.True(snap.VsRange!.Hands >= 400_000);
        Assert.Equal(100, snap.RangeFallbackPercent, 1e-9);
        Assert.Equal(100, snap.VsRange.RangeFallbackPercent, 1e-9);
    }

    [Fact]
    public async Task Mock_numbers_ace_jack_against_tight_with_25_percent_bluffs()
    {
        var range = Range.Parse(MockTight);
        Assert.Equal(128, range.Combos);
        using var engine = new OddsEngine(
            Setup("Ah Jd", opponents: 1, range: range, bluff: 25), seed: 2026, workerCount: 2);
        Assert.True(engine.IsDual);

        var snap = await RunToEnd(engine, maxHands: 400_000);
        Assert.True(snap.AnyTwo!.Hands >= 400_000);
        Assert.True(snap.VsRange!.Hands >= 400_000);

        // Mock values from sim/ranges.py: vs any two 63.8 ± 0.5, vs range 47.5 ± 0.7. Do not widen.
        Assert.InRange(snap.AnyTwo.Player.Outcome!.EquityPercent, 63.3, 64.3);
        Assert.InRange(snap.VsRange.Player.Outcome!.EquityPercent, 46.8, 48.2);
    }

    [Fact]
    public async Task Seeded_dual_runs_repeat_exactly()
    {
        async Task<OddsSnapshot> Run()
        {
            using var engine = new OddsEngine(
                Setup("Ah Jd", opponents: 2, board: "2c 7d 9h", range: Range.Preset("Standard 25%"), bluff: 25),
                seed: 77, workerCount: 2);
            Assert.True(engine.IsDual);
            Assert.False(engine.IsExact);
            return await RunToEnd(engine, maxHands: 400_000);
        }

        var a = await Run();
        var b = await Run();
        foreach (var (x, y) in new[] { (a.AnyTwo!, b.AnyTwo!), (a.VsRange!, b.VsRange!) })
        {
            Assert.Equal(x.Hands, y.Hands);
            Assert.Equal(x.Player.Outcome!.WinPercent, y.Player.Outcome!.WinPercent);
            Assert.Equal(x.Player.Outcome.TiePercent, y.Player.Outcome.TiePercent);
            Assert.Equal(x.Player.Outcome.EquityPercent, y.Player.Outcome.EquityPercent);
            Assert.Equal(Join(x.Player.Categories.Percent), Join(y.Player.Categories.Percent));
            Assert.Equal(Join(x.Opponents!.Percent), Join(y.Opponents!.Percent));
        }

        Assert.NotEqual(a.AnyTwo!.Player.Outcome!.EquityPercent, a.VsRange!.Player.Outcome!.EquityPercent);
    }

    private static string Join(IReadOnlyList<double> values) =>
        string.Join("|", values.Select(v => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));

    private static int Rank(Card a, Card b, Card[] board)
    {
        var seven = new Card[7];
        seven[0] = a;
        seven[1] = b;
        board.CopyTo(seven, 2);
        return Ranker.Evaluate7(seven);
    }

    private static bool Free((Card, Card) combo, ISet<int> dead) =>
        !dead.Contains(combo.Item1.Index) && !dead.Contains(combo.Item2.Index);

    private static HashSet<int> AvailableKeys(Range range, Card[] dead)
    {
        var deadSet = dead.Select(c => c.Index).ToHashSet();
        return range.Combinations().Where(c => Free(c, deadSet)).Select(c => Key(c.Item1, c.Item2)).ToHashSet();
    }

    private static int AvailableCombos(Range range, Card[] dead) => AvailableKeys(range, dead).Count;

    private static int Key(Card a, Card b) => Math.Min(a.Index, b.Index) * 52 + Math.Max(a.Index, b.Index);
}
