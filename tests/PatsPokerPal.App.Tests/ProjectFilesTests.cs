using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using PatsPokerPal.App.Tools;
using PatsPokerPal.App.Ui;
using Yak2D;

namespace PatsPokerPal.App.Tests;

public class ProjectFilesTests
{
    private static XDocument AppCsproj() =>
        XDocument.Load(Path.Combine(RepoPaths.AppProject, "PatsPokerPal.App.csproj"));

    private static string Property(XDocument doc, string name) =>
        doc.Descendants(name).Select(e => e.Value.Trim()).SingleOrDefault() ?? "";

    [Fact]
    public void App_targets_net10_with_the_required_switches_and_no_runtime_identifier()
    {
        var doc = AppCsproj();
        Assert.Equal("Exe", Property(doc, "OutputType"));
        Assert.Equal("net10.0", Property(doc, "TargetFramework"));
        Assert.Equal("enable", Property(doc, "Nullable"));
        Assert.Equal("enable", Property(doc, "ImplicitUsings"));
        Assert.Equal("true", Property(doc, "AllowUnsafeBlocks"));
        Assert.Empty(doc.Descendants("RuntimeIdentifier"));
        Assert.Empty(doc.Descendants("RuntimeIdentifiers"));
        string text = File.ReadAllText(Path.Combine(RepoPaths.AppProject, "PatsPokerPal.App.csproj"));
        Assert.DoesNotContain("RuntimeIdentifier", text);
    }

    [Fact]
    public void App_references_exactly_Yak2D_and_Silk_SDL_and_the_engine()
    {
        var doc = AppCsproj();
        var packages = doc.Descendants("PackageReference")
            .Select(e => $"{e.Attribute("Include")?.Value}={e.Attribute("Version")?.Value}")
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal("Silk.NET.SDL=2.23.0|Yak2D=1.3.0", string.Join("|", packages));

        var projects = doc.Descendants("ProjectReference").Select(e => e.Attribute("Include")?.Value ?? "").ToList();
        Assert.Single(projects);
        Assert.EndsWith("PatsPokerPal.Engine.csproj", projects[0]);
    }

    [Fact]
    public void App_copies_its_assets_to_the_output()
    {
        var copy = AppCsproj().Descendants("None")
            .SingleOrDefault(e => e.Attribute("Include")?.Value == "Assets\\**");
        Assert.NotNull(copy);
        Assert.Equal("PreserveNewest", copy!.Attribute("CopyToOutputDirectory")?.Value);
    }

    [Fact]
    public void Yak2D_resolves_to_1_3_0_in_the_restore_output()
    {
        string assets = Path.Combine(RepoPaths.AppProject, "obj", "project.assets.json");
        Assert.True(File.Exists(assets), "Restore the solution first: " + assets);
        using var doc = JsonDocument.Parse(File.ReadAllText(assets));
        var libraries = doc.RootElement.GetProperty("libraries").EnumerateObject().Select(p => p.Name).ToList();
        Assert.Contains("Yak2D/1.3.0", libraries);
        Assert.DoesNotContain(libraries, l => l.StartsWith("Yak2D/", StringComparison.Ordinal) && l != "Yak2D/1.3.0");
        Assert.Contains(libraries, l => l == "Silk.NET.SDL/2.23.0");
    }

    [Fact]
    public void Every_font_family_the_app_loads_has_fnt_and_page_files()
    {
        foreach (string family in FontNames.All)
        {
            var fnts = Directory.GetFiles(RepoPaths.Fonts, family + "_*.fnt");
            Assert.True(fnts.Length > 0, "No .fnt files for " + family);
            foreach (string fnt in fnts)
            {
                string page = Path.Combine(RepoPaths.Fonts, Path.GetFileNameWithoutExtension(fnt) + "_.png");
                Assert.True(File.Exists(page), "Missing page " + page);
            }
        }
    }

    [Fact]
    public void The_card_atlas_files_exist_where_the_app_loads_them()
    {
        // LoadTexture("Cards/cards") under TextureFolderRootName "Assets"; cards.json is read beside it.
        Assert.Equal("Cards/cards", AssetPaths.CardsTexture);
        Assert.Equal("Assets", AssetPaths.TextureRoot);
        Assert.True(File.Exists(Path.Combine(RepoPaths.Assets, "Cards", "cards.png")));
        Assert.True(File.Exists(Path.Combine(RepoPaths.Assets, "Cards", "cards.json")));
        Assert.Equal("Assets/Cards/cards.json", AssetPaths.CardsJson);
        Assert.Equal("Assets/Fonts", AssetPaths.FontFolder);
    }

    [Fact]
    public void Startup_config_sets_title_asset_folders_resize_and_a_live_fixed_clock()
    {
        StartupConfig config = PokerPalApp.BuildConfig(1280, 800);
        Assert.Equal("Pat's Poker Pal", config.WindowTitle);
        Assert.Equal("Assets/Fonts", config.FontFolder);
        Assert.Equal("Assets", config.TextureFolderRootName);
        Assert.True(config.WindowIsResizable);
        Assert.Equal(1280, Convert.ToInt32(config.WindowWidth));
        Assert.Equal(800, Convert.ToInt32(config.WindowHeight));
        Assert.Equal(UpdatePeriod.Fixed, config.UpdatePeriodType);
        Assert.Equal(1.0 / 60.0, Convert.ToDouble(config.FixedOrSmallestUpdateTimeStepInSeconds), 6);
        Assert.False(config.ProcessFractionalUpdatesBeforeDraw);
        Assert.False(config.RequireAtleastOneUpdatePerDraw);
    }

    [Fact]
    public void Program_sets_the_current_directory_first()
    {
        var lines = File.ReadAllLines(Path.Combine(RepoPaths.AppProject, "Program.cs"))
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith("//", StringComparison.Ordinal) && !l.StartsWith("using ", StringComparison.Ordinal))
            .ToArray();
        Assert.Equal("Directory.SetCurrentDirectory(AppContext.BaseDirectory);", lines[0]);
        Assert.Equal("SdlWindow.PreferPerMonitorDpi();", lines[1]);
    }

    [Fact]
    public void Startup_config_centres_the_window_on_the_chosen_display()
    {
        StartupConfig config = PokerPalApp.BuildConfig(1280, 800);
        Assert.Equal(0x2FFF0000, Convert.ToInt32(config.WindowPositionX));
        Assert.Equal(0x2FFF0000, Convert.ToInt32(config.WindowPositionY));

        StartupConfig second = PokerPalApp.BuildConfig(1280, 800, 2);
        Assert.Equal(0x2FFF0002, Convert.ToInt32(second.WindowPositionX));
        Assert.Equal(0x2FFF0002, Convert.ToInt32(second.WindowPositionY));
        Assert.Equal(0x2FFF0000, SdlWindow.CentredOnDisplay);
    }

    [Fact]
    public void Only_the_live_app_reads_or_writes_the_window_placement()
    {
        Assert.True(PokerPalApp.PersistsPlacement(CaptureSettings.FromEnvironment(_ => null)));
        Assert.False(PokerPalApp.PersistsPlacement(
            CaptureSettings.FromEnvironment(k => k == CaptureSettings.WindowKey ? "1152x720" : null)));
        Assert.False(PokerPalApp.PersistsPlacement(
            CaptureSettings.FromEnvironment(k => k == CaptureSettings.ShotDirKey ? Path.GetTempPath() : null)));
        Assert.False(PokerPalApp.PersistsPlacement(
            CaptureSettings.FromEnvironment(k => k == CaptureSettings.StateKey ? "c" : null)));
    }

    [Fact]
    public void Only_SdlWindow_names_Silk_SDL()
    {
        var files = AppSources()
            .Where(f => File.ReadAllText(f).Contains("Silk.NET.SDL", StringComparison.Ordinal))
            .Select(f => Path.GetFileName(f))
            .ToArray();
        Assert.Equal("SdlWindow.cs", string.Join("|", files));
    }

    [Fact]
    public void Exclusive_fullscreen_is_only_read_by_the_fullscreen_policy_and_never_set()
    {
        var mention = new Regex(@"DisplayState\.FullScreen\b");
        var files = AppSources().Where(f => mention.IsMatch(File.ReadAllText(f))).Select(f => Path.GetFileName(f)).ToArray();
        Assert.Equal("FullscreenPolicy.cs", string.Join("|", files));

        var set = new Regex(@"SetDisplayState\s*\(\s*DisplayState\.FullScreen\b");
        Assert.Empty(AppSources().Where(f => set.IsMatch(File.ReadAllText(f))));
    }

    [Fact]
    public void Solution_lists_the_app_and_engine_projects_and_their_tests()
    {
        string slnx = File.ReadAllText(Path.Combine(RepoPaths.Root, "PatsPokerPal.slnx"));
        Assert.Contains("src/PatsPokerPal.App/PatsPokerPal.App.csproj", slnx);
        Assert.Contains("src/PatsPokerPal.Engine/PatsPokerPal.Engine.csproj", slnx);
        Assert.Contains("tests/PatsPokerPal.App.Tests/PatsPokerPal.App.Tests.csproj", slnx);
        Assert.Contains("tests/PatsPokerPal.Engine.Tests/PatsPokerPal.Engine.Tests.csproj", slnx);
    }

    [Fact]
    public void There_is_no_nuget_config()
    {
        var found = new List<string>();
        var pending = new Stack<string>();
        pending.Push(RepoPaths.Root);
        while (pending.Count > 0)
        {
            string dir = pending.Pop();
            found.AddRange(Directory.GetFiles(dir).Where(f =>
                string.Equals(Path.GetFileName(f), "nuget.config", StringComparison.OrdinalIgnoreCase)));
            foreach (string sub in Directory.GetDirectories(dir))
            {
                string name = Path.GetFileName(sub);
                if (name is not (".git" or "bin" or "obj" or ".smith"))
                {
                    pending.Push(sub);
                }
            }
        }

        Assert.Empty(found);
    }

    [Fact]
    public void Only_CaptureSettings_names_the_environment_keys_and_the_readme_documents_them()
    {
        var offenders = AppSources()
            .Where(f => Path.GetFileName(f) != "CaptureSettings.cs" && File.ReadAllText(f).Contains("PPP_", StringComparison.Ordinal))
            .ToList();
        Assert.Empty(offenders);

        string readme = File.ReadAllText(Path.Combine(RepoPaths.Root, "README.md"));
        foreach (string key in CaptureSettings.AllKeys)
        {
            Assert.Contains(key, readme);
        }
    }

    [Fact]
    public void Only_the_text_helper_calls_DrawString()
    {
        var call = new Regex(@"\.DrawString\s*\(");
        var callers = AppSources().Where(f => call.IsMatch(File.ReadAllText(f))).Select(f => Path.GetFileName(f)).ToArray();
        Assert.Equal("TextHelper.cs", string.Join("|", callers));
    }

    private static IEnumerable<string> AppSources() =>
        Directory.EnumerateFiles(RepoPaths.AppProject, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal));
}
