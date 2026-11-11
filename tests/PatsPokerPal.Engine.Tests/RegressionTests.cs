using System.Reflection;
using PatsPokerPal.Engine;

namespace PatsPokerPal.Engine.Tests;

/// <summary>Legacy bugs B1-B4 from docs/legacy-analysis.md §4.</summary>
public class RegressionTests
{
    private static readonly HandRanker Ranker = HandRanker.Shared;

    private static int Rank7(string hole, string board) => Ranker.Evaluate7(Card.ParseMany(hole + " " + board));

    [Fact]
    public async Task B1_weak_river_high_card_has_an_exact_hand_in_single_mode()
    {
        var setup = new SimulationSetup
        {
            PlayerHole = Card.ParseMany("9c 8d"),
            RandomOpponents = 1,
            Board = Card.ParseMany("7h 5s 4c 3d 2h"),
        };
        Assert.Equal(SimulationMode.Single, setup.Mode);

        using var engine = new OddsEngine(setup);
        engine.Start();
        await engine.Completion;
        var snap = engine.Snapshot();

        var exact = snap.Player.ExactHand;
        Assert.NotNull(exact);
        Assert.Equal(7414, exact.Rank);
        Assert.Equal(HandCategory.HighCard, exact.Category);
        Assert.Equal("High Card, Nine (8 7 5 4)", exact.Name);

        // B5: the opponent column still reports a most-likely category at the river.
        Assert.NotNull(snap.Opponents);
        Assert.NotEmpty(snap.Opponents.MostLikely);
    }

    [Fact]
    public void B2_partner_beating_a_tied_player_and_opponent_is_a_partner_and_team_win()
    {
        const string board = "2c 7d 9h Js Kd";
        int player = Rank7("Ah 3c", board);
        int partner = Rank7("Kh Kc", board);
        int opponent = Rank7("As 4d", board);
        Assert.Equal(player, opponent); // player and opponent tie on ace-high

        var tally = new Tally();
        DealScorer.Score([player, partner, opponent], hasSecond: true, isPartner: true, tally);

        Assert.Equal(1, tally.Hands);
        Assert.Equal(1, tally.Second.Win);
        Assert.Equal(0, tally.Second.Tie);
        Assert.Equal(0, tally.Second.Lose);
        Assert.Equal(1, tally.Player.Lose);
        Assert.Equal(0, tally.Player.Tie);
        Assert.Equal(1, tally.TeamWin);
        Assert.Equal(0, tally.TeamTie);
        Assert.Equal(0, tally.TeamLose);
        Assert.Equal(1.0, tally.TeamEquitySum);
        Assert.Equal(1.0, tally.Second.EquitySum);
        Assert.Equal(0.0, tally.Player.EquitySum);
    }

    [Fact]
    public async Task B3_royal_flush_on_board_is_a_tie_for_everyone_and_sums_to_100()
    {
        var setup = new SimulationSetup
        {
            PlayerHole = Card.ParseMany("2c 3d"),
            SecondHole = Card.ParseMany("4h 5c"),
            IsPartner = true,
            RandomOpponents = 1,
            Board = Card.ParseMany("As Ks Qs Js Ts"),
        };
        Assert.Equal(SimulationMode.Partner, setup.Mode);

        using var engine = new OddsEngine(setup);
        Assert.True(engine.IsExact);
        engine.Start();
        await engine.Completion;
        var snap = engine.Snapshot();
        Assert.True(snap.IsComplete);

        var player = snap.Player.Outcome!;
        var partner = snap.SecondHand!.Outcome!;
        var team = snap.Team!;

        Assert.Equal(100, player.TiePercent);
        Assert.Equal(100, partner.TiePercent);
        Assert.Equal(100, team.TiePercent);
        Assert.Equal(0, team.LosePercent);
        Assert.Equal(0, team.WinPercent);
        OddsEngineTests.AssertSumsTo100(player);
        OddsEngineTests.AssertSumsTo100(partner);
        OddsEngineTests.AssertSumsTo100(team);

        // Three-way split: each seat holds a third of the pot, the team two thirds.
        Assert.Equal(100.0 / 3, player.EquityPercent, 1e-9);
        Assert.Equal(200.0 / 3, team.EquityPercent, 1e-9);
        Assert.Equal("Royal Flush", snap.Player.ExactHand!.Name);
    }

    [Fact]
    public void B4_all_counters_are_64_bit()
    {
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (var type in new[] { typeof(Tally), typeof(SeatTally) })
        {
            foreach (var field in type.GetFields(flags))
            {
                Assert.True(
                    field.FieldType == typeof(long) || field.FieldType == typeof(long[])
                    || field.FieldType == typeof(double) || field.FieldType == typeof(SeatTally),
                    $"{type.Name}.{field.Name} is {field.FieldType.Name}");
            }
        }

        var a = new Tally { Hands = int.MaxValue };
        var b = new Tally { Hands = int.MaxValue };
        a.Player.Win = int.MaxValue;
        b.Player.Win = int.MaxValue;
        a.OpponentCategories[0] = int.MaxValue;
        b.OpponentCategories[0] = int.MaxValue;

        var total = new Tally();
        a.MergeInto(total);
        b.MergeInto(total);
        Assert.Equal(4_294_967_294L, total.Hands);
        Assert.Equal(4_294_967_294L, total.Player.Win);
        Assert.Equal(4_294_967_294L, total.OpponentCategories[0]);
    }
}
