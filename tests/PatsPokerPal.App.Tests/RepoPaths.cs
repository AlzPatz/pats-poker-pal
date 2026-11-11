using PatsPokerPal.App.Ui;

namespace PatsPokerPal.App.Tests;

/// <summary>Paths into the repo, found by walking up from the test output to the folder holding PatsPokerPal.slnx.</summary>
internal static class RepoPaths
{
    private static readonly Lazy<string> RootPath = new(FindRoot);
    private static readonly Lazy<FontSet> FontsLazy = new(() => FontSet.Load(Fonts));
    private static readonly Lazy<CardAtlas> AtlasLazy = new(() => CardAtlas.Load(Path.Combine(Assets, "Cards", "cards.json")));

    public static string Root => RootPath.Value;

    public static string AppProject => Path.Combine(Root, "src", "PatsPokerPal.App");

    public static string Assets => Path.Combine(AppProject, "Assets");

    public static string Fonts => Path.Combine(Assets, "Fonts");

    public static FontSet LoadedFonts => FontsLazy.Value;

    public static CardAtlas LoadedAtlas => AtlasLazy.Value;

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "PatsPokerPal.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("PatsPokerPal.slnx not found above " + AppContext.BaseDirectory);
    }
}
