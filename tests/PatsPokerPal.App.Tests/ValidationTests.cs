using PatsPokerPal.App.Ui;
using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Tests;

/// <summary>
/// The blocked reasons the UI shows (<see cref="ViewModel.Gate"/>, the mock's sentences) against the engine's
/// <see cref="SimulationSetup.Validate"/>: the UI never starts a run the engine would reject, and every kind of
/// engine rejection the UI can produce shows its mock sentence. Gate is deliberately stricter in two cases the engine
/// accepts, as in the mock: the known hand switched on with fewer than two known cards set, and a board with no
/// hole cards.
/// </summary>
public class ValidationTests
{
    private static readonly Card[] Hole = Card.ParseMany("As Ah");
    private static readonly Card[] Known = Card.ParseMany("Kd Kc");
    private static readonly Card[] Board = Card.ParseMany("2c 3c 4c 5c 6c");

    /// <summary>Board shapes as filled slot offsets from Flop 1: 0–5 cards, plus the river without the turn.</summary>
    private static readonly int[][] BoardShapes =
    [
        [],
        [0],
        [0, 1],
        [0, 1, 2],
        [0, 1, 2, 3],
        [0, 1, 2, 3, 4],
        [0, 1, 2, 4],
    ];

    private static ViewModel Build(int hole, bool knownOn, int known, bool partner, int[] board, int opponents)
    {
        var slots = new Card?[ViewModel.SlotCount];
        for (int i = 0; i < hole; i++)
        {
            slots[ViewModel.You1 + i] = Hole[i];
        }

        for (int i = 0; i < known; i++)
        {
            slots[ViewModel.Known1 + i] = Known[i];
        }

        foreach (int b in board)
        {
            slots[ViewModel.Flop1 + b] = Board[b];
        }

        return new ViewModel { Slots = slots, KnownOn = knownOn, WithPartner = partner, Opponents = opponents };
    }

    private static IEnumerable<ViewModel> Grid()
    {
        for (int hole = 0; hole <= 2; hole++)
        {
            foreach (bool knownOn in new[] { false, true })
            {
                for (int known = 0; known <= 2; known++)
                {
                    foreach (bool partner in new[] { false, true })
                    {
                        foreach (var board in BoardShapes)
                        {
                            for (int opponents = 0; opponents <= 1; opponents++)
                            {
                                yield return Build(hole, knownOn, known, partner, board, opponents);
                            }
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void Whenever_the_ui_would_run_the_engine_accepts_the_setup()
    {
        int runnable = 0, blocked = 0;
        foreach (var vm in Grid())
        {
            string? gate = vm.Gate();
            string? reason = vm.ToSetup().Validate();
            if (gate is null)
            {
                runnable++;
                Assert.True(reason is null, $"Gate allows [{vm.DealKey}] but Validate says: {reason}");
            }
            else
            {
                blocked++;
            }

            // The contrapositive, stated the other way round: an engine rejection is always blocked in the UI.
            if (reason is not null)
            {
                Assert.NotNull(gate);
            }
        }

        // 3 · 2 · 3 · 2 · 7 · 2 = 504 setups; both outcomes occur.
        Assert.Equal(504, runnable + blocked);
        Assert.True(runnable > 0);
        Assert.True(blocked > 0);
    }

    [Theory]
    // Partial hole: one hole card.
    [InlineData(1, false, 0, false, 0, 1, "The player's hole cards must be both set or both empty.", "Pick your second hole card")]
    [InlineData(1, false, 0, false, 3, 1, "The player's hole cards must be both set or both empty.", "Pick your second hole card")]
    // Partial second hand: one known card.
    [InlineData(2, true, 1, false, 0, 0, "The second hand needs both hole cards.", "Pick the known hand's two cards, or switch it off")]
    [InlineData(2, true, 1, true, 3, 1, "The second hand needs both hole cards.", "Pick the partner's two cards, or switch it off")]
    // Bad board size: 1 or 2 flop cards.
    [InlineData(2, false, 0, false, 1, 1, "The board must have 0, 3, 4 or 5 cards.", "Finish the flop first (1 of 3 cards)")]
    [InlineData(2, false, 0, false, 2, 1, "The board must have 0, 3, 4 or 5 cards.", "Finish the flop first (2 of 3 cards)")]
    [InlineData(2, true, 2, false, 2, 0, "The board must have 0, 3, 4 or 5 cards.", "Finish the flop first (2 of 3 cards)")]
    // Partner with no random opponents.
    [InlineData(2, true, 2, true, 0, 0, "Partner mode needs at least one random opponent.", "Partner mode needs at least one random opponent")]
    [InlineData(2, true, 2, true, 5, 0, "Partner mode needs at least one random opponent.", "Partner mode needs at least one random opponent")]
    public void Each_engine_rejection_kind_shows_its_mock_sentence(int hole, bool knownOn, int known, bool partner,
        int boardShape, int opponents, string validate, string gate)
    {
        var vm = Build(hole, knownOn, known, partner, BoardShapes[boardShape], opponents);
        Assert.Equal(validate, vm.ToSetup().Validate());
        Assert.Equal(gate, vm.Gate());
    }

    [Fact]
    public void River_without_the_turn_is_blocked_with_its_own_sentence()
    {
        // Four board cards (Flop + River) pass the engine's size check, so only the UI blocks this shape.
        var vm = Build(2, false, 0, false, BoardShapes[6], 1);
        Assert.Equal("Add the turn before the river", vm.Gate());
    }

    [Fact]
    public void The_empty_deal_runs_fully_random()
    {
        foreach (bool knownOn in new[] { false, true })
        {
            foreach (bool partner in new[] { false, true })
            {
                var vm = Build(0, knownOn, 0, partner, BoardShapes[0], 0);
                Assert.Null(vm.Gate());
                Assert.Null(vm.ToSetup().Validate());
            }
        }
    }
}
