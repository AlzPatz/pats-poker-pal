namespace PatsPokerPal.Engine;

/// <summary>The legacy modes (<c>CalculateGameState</c>, <c>frmPPP.cs:2259-2292</c>).</summary>
public enum SimulationMode
{
    /// <summary>Only the player: hand-type distribution, no win/tie/lose.</summary>
    NoOpponent,

    /// <summary>Player against N random hands.</summary>
    Single,

    /// <summary>Player against the known second hand.</summary>
    HeadsUp,

    /// <summary>Player and the known partner as a team against N random hands (N &gt;= 1).</summary>
    Partner,
}

/// <summary>Board stage, from the number of board cards.</summary>
public enum Stage
{
    Preflop,
    Flop,
    Turn,
    River,
}

/// <summary>What to simulate. Cards not given are random.</summary>
public sealed class SimulationSetup
{
    public const int MaxRandomOpponents = 9;

    /// <summary>The player's hole cards: 2, or none for a random hand.</summary>
    public Card[] PlayerHole { get; init; } = [];

    /// <summary>The second known hand: 2 cards, or none for no second hand.</summary>
    public Card[] SecondHole { get; init; } = [];

    /// <summary>The second hand is the player's partner (only meaningful with a second hand).</summary>
    public bool IsPartner { get; init; }

    /// <summary>Number of fully random opponents, 0..9.</summary>
    public int RandomOpponents { get; init; }

    /// <summary>Board cards: 0, 3, 4 or 5.</summary>
    public Card[] Board { get; init; } = [];

    /// <summary>The range every random opponent plays (null = any two). Never applies to the known hands.</summary>
    public Range? OpponentRange { get; init; }

    /// <summary>Share of random-opponent hands dealt as any two cards instead of from the range, 0..100.</summary>
    public int BluffPercent { get; init; }

    public bool HasSecondHand => SecondHole.Length > 0;

    /// <summary>True when random opponents are dealt from a range narrower than any two.
    /// False with no random opponents (heads-up, no-opponent), whatever the range.</summary>
    public bool HasOpponentRange => RandomOpponents > 0 && OpponentRange is { IsAnyTwo: false };

    public SimulationMode Mode =>
        HasSecondHand
            ? (IsPartner ? SimulationMode.Partner : SimulationMode.HeadsUp)
            : (RandomOpponents == 0 ? SimulationMode.NoOpponent : SimulationMode.Single);

    public Stage Stage => Board.Length switch
    {
        0 => Stage.Preflop,
        3 => Stage.Flop,
        4 => Stage.Turn,
        _ => Stage.River,
    };

    /// <summary>Null when the setup is runnable, otherwise the first reason it isn't.</summary>
    public string? Validate()
    {
        if (PlayerHole.Length is not (0 or 2))
        {
            return "The player's hole cards must be both set or both empty.";
        }

        if (SecondHole.Length is not (0 or 2))
        {
            return "The second hand needs both hole cards.";
        }

        if (Board.Length is not (0 or 3 or 4 or 5))
        {
            return "The board must have 0, 3, 4 or 5 cards.";
        }

        if (RandomOpponents < 0 || RandomOpponents > MaxRandomOpponents)
        {
            return "Random opponents must be between 0 and 9.";
        }

        if (BluffPercent < 0 || BluffPercent > 100)
        {
            return "Bluffing must be between 0 and 100 percent.";
        }

        if (OpponentRange is { IsEmpty: true })
        {
            return "The opponent range is empty.";
        }

        Span<bool> seen = stackalloc bool[52];
        foreach (var card in PlayerHole.Concat(SecondHole).Concat(Board))
        {
            if (!card.IsValid)
            {
                return "A card slot holds no card.";
            }

            if (seen[card.Index])
            {
                return $"The card {card} is used more than once.";
            }

            seen[card.Index] = true;
        }

        if (Mode == SimulationMode.Partner && RandomOpponents == 0)
        {
            return "Partner mode needs at least one random opponent.";
        }

        return null;
    }
}
