using PatsPokerPal.App.Ui;

namespace PatsPokerPal.App.Tests;

/// <summary>Each mock state built once (with its engine run) and shared by the test classes.</summary>
internal static class BuiltStates
{
    private static readonly Dictionary<char, Lazy<ViewModel>> Built =
        MockStates.Letters.ToDictionary(c => c, c => new Lazy<ViewModel>(() => MockStates.Build(c)));

    public static ViewModel Get(char state) => Built[state].Value;
}
