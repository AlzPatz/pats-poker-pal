using System.Numerics;
using Yak2D;

namespace PatsPokerPal.App.Ui;

/// <summary>Hands out unique, strictly decreasing Yak2D depths (1 = back, 0 = front) in draw order.</summary>
public sealed class DepthCounter
{
    private readonly float _step;
    private float _next;

    public DepthCounter(int count)
    {
        _step = 1f / (count + 2);
        _next = 1f - _step;
    }

    public float Next()
    {
        float d = _next;
        _next = MathF.Max(0f, _next - _step);
        return d;
    }
}

/// <summary>
/// The single text entry point: every string on screen goes through <see cref="Draw"/>, the only DrawString caller.
/// It requests fontSize = style size × s, uppercases caps roles, applies letter spacing per glyph (caps +0.08em,
/// table heads +0.06em, headline and ranks −0.02em), aligns left/centre/right from the measured width, and snaps
/// the scaled text origin to whole pixels.
/// </summary>
public sealed class TextHelper
{
    private readonly FontSet _metrics;
    private readonly IReadOnlyDictionary<string, IFont> _fonts;

    public TextHelper(FontSet metrics, IReadOnlyDictionary<string, IFont> fonts)
    {
        _metrics = metrics;
        _fonts = fonts;
    }

    public void Draw(IDrawing drawing, IDrawStage stage, TextStyle style, string text, float vx, float vy, float lineHeight,
        Rgba colour, Align align, int layer, WindowFit fit, int windowWidth, int windowHeight, DepthCounter depth)
    {
        string s = TextLayout.Prepare(style, text);
        if (s.Length == 0)
        {
            return;
        }

        float size = TextLayout.RequestedSize(style.Size, fit.Scale);
        var metrics = _metrics[style.Family].At(size);
        float k = size / metrics.Size;
        float width = TextLayout.Measure(metrics, s, size, style.TrackingEm);
        float left = TextLayout.Snap(TextLayout.AlignedX(fit.X(vx), width, align));
        float top = TextLayout.Snap(TextLayout.ContentTop(fit.Y(vy), lineHeight * fit.Scale, metrics, size));

        // Yak2D's DrawString puts a line's top edge at position.Y + 0.5 × size (Screen space, y up; Assets README
        // "Metrics"). This is the one place the CSS line box is mapped to that convention.
        float screenY = windowHeight / 2f - top - 0.5f * size;
        var font = _fonts[style.Family];
        var tint = Painter.ToColour(colour);

        if (style.TrackingEm == 0)
        {
            drawing.DrawString(stage, CoordinateSpace.Screen, s, tint, size, new Vector2(left - windowWidth / 2f, screenY),
                TextJustify.Left, depth.Next(), layer, font, true);
            return;
        }

        // DrawString has no tracking: draw per glyph, advancing xadvance·k + kerning·k + tracking·size.
        float pen = left;
        for (int i = 0; i < s.Length; i++)
        {
            if (i > 0)
            {
                pen += metrics.Kerning(s[i - 1], s[i]) * k;
            }

            if (s[i] != ' ')
            {
                drawing.DrawString(stage, CoordinateSpace.Screen, s[i].ToString(), tint, size,
                    new Vector2(pen - windowWidth / 2f, screenY), TextJustify.Left, depth.Next(), layer, font, true);
            }

            pen += metrics.Glyph(s[i]).XAdvance * k + style.TrackingEm * size;
        }
    }
}
