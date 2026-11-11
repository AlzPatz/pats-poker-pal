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
    /// The string actually drawn for a style: caps roles are uppercased in code, everything else is drawn as given.
    /// Every baked subfont carries '×' (U+00D7) and '▸' (U+25B8) (Assets/README.md), so the footer's "2 × …" and
    /// "Monte Carlo ×2" draw the real glyph.
    /// </summary>
    public static string Prepare(TextStyle style, string text) =>
        style.Upper ? text.ToUpperInvariant() : text;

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

    /// <summary>
    /// The widest a styled string can draw (virtual px) at any window scale: the styled measure taken through each
    /// baked subfont of the family, scaled to the style's size. The text helper draws with
    /// the bake picked for size × scale, and the rounded advances differ per bake: Mono 600 digits are 8 px at the
    /// 14 px bake but 8.27–8.67 virtual px through the 13, 18, 20, 21, 22 … bakes, so the 14 px measure alone
    /// understates what most windows draw.
    /// </summary>
    public static float MeasureWidest(FontSet fonts, TextStyle style, string text)
    {
        string prepared = Prepare(style, text);
        float widest = 0;
        foreach (var font in fonts[style.Family].Subfonts)
        {
            widest = MathF.Max(widest, Measure(font, prepared, style.Size, style.TrackingEm));
        }

        return widest;
    }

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
