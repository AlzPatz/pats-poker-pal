namespace PatsPokerPal.App.Ui;

/// <summary>Pure text maths shared by the scene builder (virtual px) and the text helper (window px).</summary>
public static class TextLayout
{
    /// <summary>The font size to request from Yak2D: the style's CSS size times the window scale.</summary>
    public static float RequestedSize(float styleSize, float scale) => styleSize * scale;

    /// <summary>The smallest baked size ≥ <paramref name="requested"/>, else the largest (FontModel.SubFontAtSize).</summary>
    public static int PickBaked(IEnumerable<int> bakedSizes, float requested)
    {
        int best = int.MaxValue;
        int largest = int.MinValue;
        foreach (int size in bakedSizes)
        {
            largest = Math.Max(largest, size);
            if (size >= requested && size < best)
            {
                best = size;
            }
        }

        if (largest == int.MinValue)
        {
            throw new ArgumentException("No baked sizes.", nameof(bakedSizes));
        }

        return best == int.MaxValue ? largest : best;
    }

    /// <summary>
    /// The string actually drawn for a style (caps roles are uppercased in code). '×' (the footer's "2 × …" and
    /// "Monte Carlo ×2") is not in the baked character set (Assets/README.md), so 'x' stands in for it rather than
    /// the '?' a missing glyph draws as.
    /// </summary>
    public static string Prepare(TextStyle style, string text) =>
        (style.Upper ? text.ToUpperInvariant() : text).Replace('×', 'x');

    /// <summary>
    /// Width at <paramref name="size"/> px: Σ xadvance·(size/baked) + Σ kerning·(size/baked) + tracking·size after
    /// every glyph (as CSS letter-spacing does). Unknown characters measure as '?'.
    /// </summary>
    public static float Measure(BitmapFontMetrics font, string text, float size, float trackingEm)
    {
        float k = size / font.Size;
        float width = 0;
        for (int i = 0; i < text.Length; i++)
        {
            width += font.Glyph(text[i]).XAdvance * k;
            if (i > 0)
            {
                width += font.Kerning(text[i - 1], text[i]) * k;
            }

            width += trackingEm * size;
        }

        return width;
    }

    public static float Measure(FontFamily family, string text, float size, float trackingEm) =>
        Measure(family.At(size), text, size, trackingEm);

    /// <summary>Width of a styled string at the style's own size (virtual px).</summary>
    public static float Measure(FontSet fonts, TextStyle style, string text) =>
        Measure(fonts[style.Family], Prepare(style, text), style.Size, style.TrackingEm);

    /// <summary>Left edge of a run of <paramref name="width"/> anchored at <paramref name="x"/>.</summary>
    public static float AlignedX(float x, float width, Align align) => align switch
    {
        Align.Centre => x - width / 2f,
        Align.Right => x - width,
        _ => x,
    };

    /// <summary>Whole-pixel snap for text origins.</summary>
    public static float Snap(float v) => MathF.Round(v);

    /// <summary>
    /// Top of the font's line (ascent + descent) inside a CSS line box: CSS centres the content area in the
    /// line box (half-leading on each side).
    /// </summary>
    public static float ContentTop(float lineTop, float lineHeight, BitmapFontMetrics font, float size) =>
        lineTop + (lineHeight - font.LineHeight * (size / font.Size)) / 2f;

    /// <summary>Baseline y of text set in a CSS line box.</summary>
    public static float Baseline(float lineTop, float lineHeight, BitmapFontMetrics font, float size) =>
        ContentTop(lineTop, lineHeight, font, size) + font.Base * (size / font.Size);

    /// <summary>The line-box top that puts a font's baseline at <paramref name="baseline"/>.</summary>
    public static float LineTopForBaseline(float baseline, float lineHeight, BitmapFontMetrics font, float size) =>
        baseline - font.Base * (size / font.Size) - (lineHeight - font.LineHeight * (size / font.Size)) / 2f;
}
