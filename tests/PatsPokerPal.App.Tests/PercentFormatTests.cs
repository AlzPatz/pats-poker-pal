using PatsPokerPal.App.Ui;

namespace PatsPokerPal.App.Tests;

/// <summary>Every on-screen probability is one decimal place, rounded half away from zero (decision 2ea95b9a).</summary>
public class PercentFormatTests
{
    [Theory]
    [InlineData(82.315, "82.3")]
    [InlineData(60.12, "60.1")]
    [InlineData(99.96, "100.0")]
    public void Value_is_one_decimal_place(double v, string expected) => Assert.Equal(expected, PercentFormat.Value(v));

    [Theory]
    [InlineData(0.04, "<0.1")]
    [InlineData(0.0, "0")]
    [InlineData(100.0, "100.0")]
    public void Cell_shows_less_than_for_tiny_values_and_zero_for_true_zero(double v, string expected) =>
        Assert.Equal(expected, PercentFormat.Cell(v));

    [Theory]
    [InlineData(0.18, false, "±0.2")]
    [InlineData(0.03, false, "±<0.1")]
    [InlineData(0.0, true, "±0")]
    [InlineData(0.18, true, "±0")]
    public void Margin_is_one_decimal_place_or_zero_when_exact_and_complete(double margin, bool exactComplete, string expected) =>
        Assert.Equal(expected, PercentFormat.Margin(margin, exactComplete));

    [Theory]
    [InlineData(495, 990, "50%")]
    [InlineData(989, 990, "99%")]
    [InlineData(990, 990, "100%")]
    [InlineData(0, 990, "0%")]
    [InlineData(5, 0, "0%")]
    public void Progress_is_a_whole_number_rounded_down(long done, long total, string expected) =>
        Assert.Equal(expected, PercentFormat.Progress(done, total));
}
