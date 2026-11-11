using System.Globalization;

namespace PatsPokerPal.App.Ui;

/// <summary>
/// The one place that formats a probability for the screen (decision 2ea95b9a): one decimal place, rounded half
/// away from zero on the value (so 99.96 gives "100.0"), invariant culture. Speed, counts and times are not
/// percentages and keep their own formats in <see cref="ViewModel"/>.
/// </summary>
public static class PercentFormat
{
    private static double Round1(double v) => Math.Round(v, 1, MidpointRounding.AwayFromZero);

    /// <summary>A percentage to 1 dp, without the "%" sign (82.315 → "82.3").</summary>
    public static string Value(double v) => Round1(v).ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>Category cell: "0" for a true zero, "&lt;0.1" when non-zero but rounding to 0.0, else 1 dp.</summary>
    public static string Cell(double v)
    {
        if (v == 0)
        {
            return "0";
        }

        return Round1(v) == 0 ? "<0.1" : Value(v);
    }

    /// <summary>
    /// The equity margin: "±0" when exact and complete, "±&lt;0.1" when non-zero but rounding to 0.0, else "±" plus
    /// 1 dp.
    /// </summary>
    public static string Margin(double margin, bool exactComplete)
    {
        if (exactComplete)
        {
            return "±0";
        }

        if (margin != 0 && Round1(margin) == 0)
        {
            return "±<0.1";
        }

        return "±" + Value(margin);
    }

    /// <summary>
    /// Progress of an exact enumeration as a whole-number "n%", rounded down so "100%" only shows once every deal
    /// is counted; "0%" when the total is unknown.
    /// </summary>
    public static string Progress(long done, long total)
    {
        long pct = total <= 0 ? 0 : (long)Math.Floor(100.0 * done / total);
        pct = Math.Clamp(pct, 0, 100);
        return pct.ToString(CultureInfo.InvariantCulture) + "%";
    }
}
