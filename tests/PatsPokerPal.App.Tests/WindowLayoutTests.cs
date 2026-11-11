using PatsPokerPal.App.Ui;

namespace PatsPokerPal.App.Tests;

public class WindowLayoutTests
{
    [Theory]
    [InlineData(1280, 800, 1.0, 0.0, 0.0)]
    [InlineData(1152, 720, 0.9, 0.0, 0.0)]
    [InlineData(1920, 1080, 1.35, 96.0, 0.0)]
    [InlineData(2560, 1600, 2.0, 0.0, 0.0)]
    public void Fit_scales_uniformly_and_centres_with_bands(int w, int h, double scale, double offsetX, double offsetY)
    {
        var fit = WindowLayout.Fit(w, h);
        Assert.Equal(scale, fit.Scale, 4);
        Assert.Equal(offsetX, fit.OffsetX, 3);
        Assert.Equal(offsetY, fit.OffsetY, 3);
    }

    [Fact]
    public void Fit_puts_the_band_on_the_long_axis()
    {
        var tall = WindowLayout.Fit(1280, 1000);
        Assert.Equal(1.0, tall.Scale, 4);
        Assert.Equal(0.0, tall.OffsetX, 3);
        Assert.Equal(100.0, tall.OffsetY, 3);
    }

    [Fact]
    public void Virtual_points_map_to_window_pixels_through_scale_and_offset()
    {
        var fit = WindowLayout.Fit(1920, 1080);
        Assert.Equal(96.0, fit.X(0), 3);
        Assert.Equal(96.0 + 1280 * 1.35, fit.X(1280), 2);
        Assert.Equal(1080.0, fit.Y(800), 2);
    }

    [Fact]
    public void Minimum_and_virtual_sizes_are_the_style_guide_values()
    {
        Assert.Equal(1280, WindowLayout.VirtualWidth);
        Assert.Equal(800, WindowLayout.VirtualHeight);
        Assert.Equal(1152, WindowLayout.MinWidth);
        Assert.Equal(720, WindowLayout.MinHeight);
    }

    [Theory]
    [InlineData(2880, 1800, 2360, 1475)] // h: 0.85 × 1736 = 1475.6 → 1475, w = 1475 × 1.6
    [InlineData(1920, 1080, 1380, 863)] // h: 0.85 × 1016 = 863.6 → 863, w = 1380.8 → 1380
    [InlineData(2560, 1440, 1870, 1169)] // h: 0.85 × 1376 = 1169.6 → 1169, w = 1870.4 → 1870
    [InlineData(3840, 1080, 1380, 863)] // ultrawide: height bound
    [InlineData(1440, 900, 1152, 720)] // 0.85 × 836 = 710.6 < 720, clamped to the minimum
    [InlineData(1280, 800, 1152, 720)] // smaller than the minimum
    [InlineData(0, 0, 1280, 800)] // unknown → default
    public void DefaultSize_is_the_largest_16x10_size_in_85_percent_of_the_screen(int uw, int uh, int w, int h)
    {
        var (dw, dh) = WindowLayout.DefaultSize(uw, uh);
        Assert.Equal(w, dw);
        Assert.Equal(h, dh);
        Assert.True(Math.Abs(dw - dh * 1.6) <= 1.0, $"{dw}×{dh} is not 16:10 within 1px");
    }

    [Fact]
    public void DefaultSize_on_a_2880x1800_panel_fills_about_85_percent_of_the_height()
    {
        var (w, h) = WindowLayout.DefaultSize(2880, 1800);
        double available = 1800 - WindowLayout.TitleBarAllowance;
        Assert.True(Math.Abs(w - h * 1.6) <= 1.0, $"{w}×{h} is not 16:10 within 1px");
        Assert.True(h <= 0.85 * available, $"height {h} exceeds 85% of {available}");
        Assert.True(h > 0.80 * available, $"height {h} is not above 80% of {available}");
    }

    [Fact]
    public void DefaultSize_on_a_1920x1080_monitor_is_larger_than_1280x800()
    {
        var (w, h) = WindowLayout.DefaultSize(1920, 1080);
        Assert.True(Math.Abs(w - h * 1.6) <= 1.0, $"{w}×{h} is not 16:10 within 1px");
        Assert.True(w > WindowLayout.VirtualWidth && h > WindowLayout.VirtualHeight, $"{w}×{h} is not larger than 1280×800");
    }

    [Theory]
    [InlineData(1366, 768, 1152, 688)]
    [InlineData(1024, 768, 1024, 688)]
    [InlineData(800, 600, 800, 520)]
    public void DefaultSize_on_a_screen_smaller_than_the_minimum_is_the_minimum_that_fits(int uw, int uh, int w, int h)
    {
        Assert.Equal(WindowLayout.MinSize(uw, uh), WindowLayout.DefaultSize(uw, uh));
        Assert.Equal((w, h), WindowLayout.DefaultSize(uw, uh));
    }

    [Theory]
    [InlineData(3456, 2096, 1152, 720)]
    [InlineData(1366, 728, 1152, 648)]
    [InlineData(1024, 700, 1024, 620)]
    [InlineData(0, 0, 1, 1)]
    public void MinSize_shrinks_to_fit_small_screens(int uw, int uh, int w, int h)
    {
        Assert.Equal((w, h), WindowLayout.MinSize(uw, uh));
    }

    [Fact]
    public void Allowances_are_64_for_the_default_and_80_for_the_minimum()
    {
        Assert.Equal(64, WindowLayout.TitleBarAllowance);
        Assert.Equal(80, WindowLayout.MinTitleBarAllowance);
    }

    [Fact]
    public void DefaultSize_on_a_1366x728_laptop_fits_below_the_title_bar()
    {
        var (w, h) = WindowLayout.DefaultSize(1366, 728);
        Assert.True(w <= 1366 && h <= 648, $"{w}×{h} does not fit inside 1366×648");
    }
}
