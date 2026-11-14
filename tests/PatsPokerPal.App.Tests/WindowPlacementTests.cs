using PatsPokerPal.App.Ui;
using Yak2D;

namespace PatsPokerPal.App.Tests;

/// <summary>Where the window opens from a saved placement and the displays' usable bounds, and the placement file.</summary>
public class WindowPlacementTests
{
    private static readonly PixelRect Laptop = new(0, 64, 3456, 2096);
    private static readonly PixelRect NormalRect = new(346, 290, 2764, 1728);

    [Fact]
    public void Leaving_borderless_fullscreen_into_normal_restores_the_normal_position()
    {
        Assert.Equal<(int X, int Y)?>((346, 290), WindowPlacement.AfterStateChange(DisplayState.BorderlessFullScreen, DisplayState.Normal, NormalRect));
    }

    [Fact]
    public void Leaving_exclusive_fullscreen_into_normal_restores_the_normal_position()
    {
        Assert.Equal<(int X, int Y)?>((346, 290), WindowPlacement.AfterStateChange(DisplayState.FullScreen, DisplayState.Normal, NormalRect));
    }

    [Fact]
    public void Leaving_fullscreen_into_maximised_restores_nothing()
    {
        Assert.Null(WindowPlacement.AfterStateChange(DisplayState.BorderlessFullScreen, DisplayState.Maximised, NormalRect));
    }

    [Fact]
    public void Staying_normal_restores_nothing()
    {
        Assert.Null(WindowPlacement.AfterStateChange(DisplayState.Normal, DisplayState.Normal, NormalRect));
    }

    [Fact]
    public void No_normal_rect_restores_nothing()
    {
        Assert.Null(WindowPlacement.AfterStateChange(DisplayState.BorderlessFullScreen, DisplayState.Normal, null));
        Assert.Null(WindowPlacement.AfterStateChange(DisplayState.FullScreen, DisplayState.Normal, null));
    }

    [Fact]
    public void Settle_lasts_60_frames()
    {
        Assert.Equal(60, WindowPlacement.SettleFrames);
    }

    [Fact]
    public void Settle_step_sets_nothing_when_the_window_is_at_the_normal_rect()
    {
        Assert.Equal((false, false), WindowPlacement.SettleStep(NormalRect, NormalRect));
    }

    [Fact]
    public void Settle_step_sets_the_position_when_only_y_differs()
    {
        Assert.Equal((true, false), WindowPlacement.SettleStep(NormalRect with { Y = 364 }, NormalRect));
    }

    [Fact]
    public void Settle_step_sets_the_size_when_only_height_differs()
    {
        Assert.Equal((false, true), WindowPlacement.SettleStep(NormalRect with { Height = 1802 }, NormalRect));
    }

    [Fact]
    public void Settle_step_sets_both_when_position_and_size_differ()
    {
        Assert.Equal((true, true), WindowPlacement.SettleStep(NormalRect with { Y = 138, Height = 1802 }, NormalRect));
    }

    [Fact]
    public void Nothing_saved_opens_at_the_default_size_centred_on_display_0()
    {
        var plan = WindowPlacement.Plan(null, [Laptop]);
        Assert.Equal(new OpenPlan(2763, 1727, 0, null, false), plan);
    }

    [Fact]
    public void No_displays_opens_at_1280x800_centred_on_display_0()
    {
        var plan = WindowPlacement.Plan(null, []);
        Assert.Equal(new OpenPlan(1280, 800, 0, null, false), plan);

        var withSaved = WindowPlacement.Plan(new WindowPlacement(10, 10, 1600, 1000, true), []);
        Assert.Equal(new OpenPlan(1280, 800, 0, null, false), withSaved);
    }

    [Fact]
    public void A_saved_placement_on_screen_restores_its_size_and_position()
    {
        var plan = WindowPlacement.Plan(new WindowPlacement(400, 374, 1600, 1000, false), [Laptop]);
        Assert.Equal(1600, plan.Width);
        Assert.Equal(1000, plan.Height);
        Assert.Equal(0, plan.DisplayIndex);
        Assert.Equal<(int, int)?>((400, 374), plan.RestorePosition);
        Assert.False(plan.Maximise);
    }

    [Fact]
    public void A_saved_size_below_the_minimum_is_clamped_up_to_it()
    {
        var plan = WindowPlacement.Plan(new WindowPlacement(100, 100, 900, 500, false), [new PixelRect(0, 0, 1920, 1080)]);
        Assert.Equal(1152, plan.Width);
        Assert.Equal(720, plan.Height);
        Assert.Equal<(int, int)?>((100, 100), plan.RestorePosition);
    }

    [Fact]
    public void An_off_screen_placement_opens_centred_on_display_0_keeping_a_size_that_fits()
    {
        var display = new PixelRect(0, 0, 1920, 1040);
        var plan = WindowPlacement.Plan(new WindowPlacement(5000, 5000, 1600, 1000, false), [display]);
        Assert.Null(plan.RestorePosition);
        Assert.Equal(0, plan.DisplayIndex);
        Assert.Equal(1600, plan.Width);
        Assert.Equal(1000, plan.Height);
    }

    [Fact]
    public void An_off_screen_placement_too_big_for_display_0_opens_at_its_default_size()
    {
        var display = new PixelRect(0, 0, 1920, 1040);
        var plan = WindowPlacement.Plan(new WindowPlacement(5000, 5000, 3000, 2000, true), [display]);
        Assert.Null(plan.RestorePosition);
        Assert.Equal(0, plan.DisplayIndex);
        Assert.Equal(WindowLayout.DefaultSize(1920, 1040), (plan.Width, plan.Height));
        Assert.True(plan.Maximise);
    }

    [Fact]
    public void A_placement_on_the_second_display_opens_there_maximised()
    {
        var plan = WindowPlacement.Plan(
            new WindowPlacement(2100, 200, 1600, 1000, true),
            [new PixelRect(0, 0, 1920, 1040), new PixelRect(1920, 0, 2560, 1400)]);
        Assert.Equal(1, plan.DisplayIndex);
        Assert.Equal<(int, int)?>((2100, 200), plan.RestorePosition);
        Assert.True(plan.Maximise);
        Assert.Equal(1600, plan.Width);
        Assert.Equal(1000, plan.Height);
    }

    [Fact]
    public void On_a_small_laptop_a_saved_minimum_size_shrinks_to_fit_below_the_title_bar()
    {
        var plan = WindowPlacement.Plan(new WindowPlacement(0, 0, 1152, 720, false), [new PixelRect(0, 0, 1366, 728)]);
        Assert.Equal(1152, plan.Width);
        Assert.Equal(648, plan.Height);
        Assert.Equal(0, plan.DisplayIndex);
        Assert.Equal<(int, int)?>((0, 0), plan.RestorePosition);
    }

    [Fact]
    public void Rectangles_intersect_only_with_positive_overlap()
    {
        var a = new PixelRect(0, 0, 100, 100);
        Assert.True(a.Intersects(new PixelRect(99, 99, 10, 10)));
        Assert.False(a.Intersects(new PixelRect(100, 0, 10, 10))); // touching edge only
        Assert.False(a.Intersects(new PixelRect(10, 10, 0, 10))); // no area
    }

    [Fact]
    public void The_file_lives_under_the_application_data_folder()
    {
        Assert.Equal("window.json", WindowPlacement.FileName);
        string expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PatsPokerPal", "window.json");
        Assert.Equal(expected, WindowPlacement.DefaultPath());
    }

    [Fact]
    public void Save_then_load_round_trips_every_field_in_camel_case()
    {
        string dir = NewTempDir();
        try
        {
            string path = Path.Combine(dir, "nested", WindowPlacement.FileName);
            var saved = new WindowPlacement(-120, 374, 1600, 1000, true);
            Assert.True(WindowPlacement.Save(path, saved));
            Assert.Equal(saved, WindowPlacement.Load(path));

            string text = File.ReadAllText(path);
            foreach (string key in new[] { "\"x\"", "\"y\"", "\"width\"", "\"height\"", "\"maximised\"" })
            {
                Assert.Contains(key, text);
            }
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{\"width\":0,\"height\":720,\"x\":1,\"y\":2,\"maximised\":false}")]
    [InlineData("{\"x\":5}")]
    [InlineData("not json")]
    public void Load_is_null_for_bad_files(string content)
    {
        string dir = NewTempDir();
        try
        {
            string path = Path.Combine(dir, WindowPlacement.FileName);
            File.WriteAllText(path, content);
            Assert.Null(WindowPlacement.Load(path));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Load_is_null_for_a_missing_file()
    {
        string dir = NewTempDir();
        try
        {
            Assert.Null(WindowPlacement.Load(Path.Combine(dir, WindowPlacement.FileName)));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Save_under_a_file_returns_false_without_throwing()
    {
        string dir = NewTempDir();
        try
        {
            string blocker = Path.Combine(dir, "blocker");
            File.WriteAllText(blocker, "a file, not a folder");
            string path = Path.Combine(blocker, "sub", WindowPlacement.FileName);
            Assert.False(WindowPlacement.Save(path, new WindowPlacement(1, 2, 1152, 720, false)));
            Assert.Null(WindowPlacement.Load(path));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    private static string NewTempDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), "ppp-window-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }
}
