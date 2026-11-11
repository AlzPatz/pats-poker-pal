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
    [InlineData(2560, 1440, 1280, 800)] // fits
    [InlineData(1440, 900, 1280, 800)] // 900 − 64 = 836 ≥ 800
    [InlineData(1280, 864, 1280, 800)] // exactly fits
    [InlineData(1280, 800, 1177, 736)] // k = 736/800 = 0.92
    [InlineData(1366, 768, 1152, 720)] // k = 0.88 → 1126×704, clamped to the minimum
    [InlineData(0, 0, 1280, 800)] // unknown → default
    public void Default_size_is_1280x800_or_the_largest_whole_size_that_fits(int uw, int uh, int w, int h)
    {
        var (dw, dh) = WindowLayout.DefaultSize(uw, uh);
        Assert.Equal(w, dw);
        Assert.Equal(h, dh);
    }
}
