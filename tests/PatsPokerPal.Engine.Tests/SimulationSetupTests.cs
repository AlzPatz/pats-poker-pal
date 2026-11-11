using PatsPokerPal.Engine;

namespace PatsPokerPal.Engine.Tests;

public class SimulationSetupTests
{
    private static SimulationSetup Setup(string player = "", string second = "", bool partner = false,
        int opponents = 0, string board = "") => new()
    {
        PlayerHole = Card.ParseMany(player),
        SecondHole = Card.ParseMany(second),
        IsPartner = partner,
        RandomOpponents = opponents,
        Board = Card.ParseMany(board),
    };

    [Theory]
    [InlineData("", false, 0, SimulationMode.NoOpponent)]
    [InlineData("", false, 3, SimulationMode.Single)]
    [InlineData("Qs Qd", false, 0, SimulationMode.HeadsUp)]
    [InlineData("Qs Qd", true, 2, SimulationMode.Partner)]
    [InlineData("", true, 0, SimulationMode.NoOpponent)]
    [InlineData("", true, 1, SimulationMode.Single)]
    public void Mode_follows_the_legacy_table(string second, bool partner, int opponents, SimulationMode expected)
    {
        var setup = Setup("Ah Kh", second, partner, opponents);
        Assert.Equal(expected, setup.Mode);
        Assert.Null(setup.Validate());
    }

    [Fact]
    public void Valid_setup_has_no_reason()
    {
        Assert.Null(Setup("Ah Kh", "Qs Qd", board: "2c 7d 9h").Validate());
        Assert.Null(Setup().Validate());
        Assert.Null(Setup(board: "2c 7d 9h Js").Validate());
        Assert.Null(Setup("Ah Kh", opponents: 9, board: "2c 7d 9h Js Kd").Validate());
    }

    [Fact]
    public void Duplicate_card_is_rejected()
    {
        Assert.NotNull(Setup("Ah Kh", "Kh Qd").Validate());
        Assert.NotNull(Setup("Ah Kh", board: "Ah 7d 9h").Validate());
    }

    [Theory]
    [InlineData("2c")]
    [InlineData("2c 7d")]
    [InlineData("2c 7d 9h Js Kd 3s")]
    public void Board_of_one_two_or_more_than_five_cards_is_rejected(string board)
    {
        Assert.NotNull(Setup("Ah Kh", opponents: 1, board: board).Validate());
    }

    [Fact]
    public void Partial_hole_cards_are_rejected()
    {
        Assert.NotNull(Setup("Ah", opponents: 1).Validate());
        Assert.NotNull(Setup("Ah Kh", "Qs").Validate());
        Assert.NotNull(Setup("Ah Kh Qh", opponents: 1).Validate());
    }

    [Fact]
    public void Partner_with_no_opponents_is_rejected()
    {
        Assert.NotNull(Setup("Ah Kh", "Qs Qd", partner: true, opponents: 0).Validate());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10)]
    public void Random_opponents_outside_zero_to_nine_are_rejected(int opponents)
    {
        Assert.NotNull(Setup("Ah Kh", opponents: opponents).Validate());
    }

    [Fact]
    public void Engine_refuses_an_invalid_setup()
    {
        Assert.Throws<ArgumentException>(() => new OddsEngine(Setup("Ah Kh", board: "2c")));
    }

    [Theory]
    [InlineData("", Stage.Preflop)]
    [InlineData("2c 7d 9h", Stage.Flop)]
    [InlineData("2c 7d 9h Js", Stage.Turn)]
    [InlineData("2c 7d 9h Js Kd", Stage.River)]
    public void Stage_follows_the_board(string board, Stage expected)
    {
        Assert.Equal(expected, Setup(board: board).Stage);
    }
}
