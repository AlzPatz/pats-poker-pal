using System.Numerics;
using Yak2D;

namespace PatsPokerPal.App.Ui;

/// <summary>
/// The only Yak2D-drawing code for shapes and sprites: converts virtual-px draw ops to window pixels with
/// <see cref="WindowLayout.Fit"/> (every coordinate × s plus the band offset) and queues them on a draw stage in
/// Screen space (camera virtual resolution = window pixels, so Screen space is 1:1). Text goes to
/// <see cref="TextHelper"/>.
/// </summary>
public sealed class Painter
{
    /// <summary>Segments per rounded corner.</summary>
    public const int CornerSegments = 8;

    private static readonly int[] QuadIndices = [0, 1, 2, 2, 1, 3];

    private readonly CardAtlas _atlas;
    private readonly TextHelper _text;

    public Painter(CardAtlas atlas, TextHelper text)
    {
        _atlas = atlas;
        _text = text;
    }

    public static Colour ToColour(Rgba c) => new(c.R, c.G, c.B, c.A);

    public void Paint(IDrawing draw, IDrawStage stage, ITexture atlasTexture, IReadOnlyList<DrawOp> ops, int windowWidth,
        int windowHeight)
    {
        var fit = WindowLayout.Fit(windowWidth, windowHeight);
        int slots = 0;
        foreach (var op in ops)
        {
            slots += op is TextOp t ? t.Text.Length : 1;
        }

        var depth = new DepthCounter(slots);
        var frame = new Frame(draw, stage, atlasTexture, fit, windowWidth, windowHeight, depth);

        // Stable by layer, then list order (later ops draw in front with smaller depths).
        foreach (var op in ops.OrderBy(o => o.Layer))
        {
            switch (op)
            {
                case RectOp r:
                    Quad(frame, Px(fit, r.Rect), r.Colour, r.Layer);
                    break;
                case RoundedRectOp rr:
                    RoundedRect(frame, Px(fit, rr.Rect), rr.Radius * fit.Scale, rr.Colour, rr.Layer);
                    break;
                case OutlineOp o:
                    Ring(frame, Px(fit, o.Rect), o.Radius * fit.Scale, o.Thickness * fit.Scale, o.Colour, o.Layer);
                    break;
                case SpriteOp s:
                    Sprite(frame, s);
                    break;
                case TextOp t:
                    _text.Draw(draw, stage, t.Style, t.Text, t.X, t.Y, t.LineHeight, t.Colour, t.Align, t.Layer, fit,
                        windowWidth, windowHeight, depth);
                    break;
            }
        }
    }

    private sealed record Frame(IDrawing Draw, IDrawStage Stage, ITexture Atlas, WindowFit Fit, int Width, int Height,
        DepthCounter Depth)
    {
        /// <summary>Window px (top-left, y down) to Yak2D Screen space (centre origin, y up).</summary>
        public Vector2 Screen(float x, float y) => new(x - Width / 2f, Height / 2f - y);
    }

    private static RectF Px(WindowFit fit, RectF r) => new(fit.X(r.X), fit.Y(r.Y), r.W * fit.Scale, r.H * fit.Scale);

    private static Vertex2D V(Vector2 position, float u = 0, float v = 0) => new()
    {
        Position = position,
        TexCoord0 = new Vector2(u, v),
        TexCoord1 = new Vector2(u, v),
        TexWeighting = 1f,
        Colour = new Colour(1f, 1f, 1f, 1f),
    };

    private static void Submit(Frame f, FillType fill, Vertex2D[] vertices, int[] indices, Rgba colour, int layer)
    {
        if (colour.A <= 0)
        {
            return;
        }

        f.Draw.Draw(f.Stage, CoordinateSpace.Screen, fill, vertices, indices, ToColour(colour), f.Atlas, f.Atlas,
            TextureCoordinateMode.Mirror, TextureCoordinateMode.Mirror, f.Depth.Next(), layer, false);
    }

    private static void Quad(Frame f, RectF r, Rgba colour, int layer)
    {
        var vertices = new[]
        {
            V(f.Screen(r.X, r.Y)),
            V(f.Screen(r.Right, r.Y)),
            V(f.Screen(r.X, r.Bottom)),
            V(f.Screen(r.Right, r.Bottom)),
        };
        Submit(f, FillType.Coloured, vertices, QuadIndices, colour, layer);
    }

    private void Sprite(Frame f, SpriteOp s)
    {
        if (!_atlas.TryGet(s.Key, out _))
        {
            return;
        }

        var r = Px(f.Fit, s.Rect);
        var (u0, v0, u1, v1) = _atlas.Uv(s.Key);
        var vertices = new[]
        {
            V(f.Screen(r.X, r.Y), u0, v0),
            V(f.Screen(r.Right, r.Y), u1, v0),
            V(f.Screen(r.X, r.Bottom), u0, v1),
            V(f.Screen(r.Right, r.Bottom), u1, v1),
        };
        Submit(f, FillType.Textured, vertices, QuadIndices, s.Tint, s.Layer);
    }

    /// <summary>Perimeter of a rounded rect in window px, clockwise from the top-left arc.</summary>
    public static List<Vector2> Perimeter(RectF r, float radius)
    {
        float rad = MathF.Max(0, MathF.Min(radius, MathF.Min(r.W, r.H) / 2f));
        var points = new List<Vector2>(4 * (CornerSegments + 1));
        (float Cx, float Cy, float Start)[] corners =
        [
            (r.X + rad, r.Y + rad, MathF.PI),
            (r.Right - rad, r.Y + rad, 1.5f * MathF.PI),
            (r.Right - rad, r.Bottom - rad, 0f),
            (r.X + rad, r.Bottom - rad, 0.5f * MathF.PI),
        ];
        foreach (var (cx, cy, start) in corners)
        {
            for (int i = 0; i <= CornerSegments; i++)
            {
                float a = start + 0.5f * MathF.PI * i / CornerSegments;
                points.Add(new Vector2(cx + rad * MathF.Cos(a), cy + rad * MathF.Sin(a)));
            }
        }

        return points;
    }

    private static void RoundedRect(Frame f, RectF r, float radius, Rgba colour, int layer)
    {
        if (radius <= 0)
        {
            Quad(f, r, colour, layer);
            return;
        }

        var perimeter = Perimeter(r, radius);
        var vertices = new Vertex2D[perimeter.Count + 1];
        vertices[0] = V(f.Screen(r.CentreX, r.CentreY));
        for (int i = 0; i < perimeter.Count; i++)
        {
            vertices[i + 1] = V(f.Screen(perimeter[i].X, perimeter[i].Y));
        }

        var indices = new int[perimeter.Count * 3];
        for (int i = 0; i < perimeter.Count; i++)
        {
            indices[3 * i] = 0;
            indices[3 * i + 1] = 1 + i;
            indices[3 * i + 2] = 1 + (i + 1) % perimeter.Count;
        }

        Submit(f, FillType.Coloured, vertices, indices, colour, layer);
    }

    private static void Ring(Frame f, RectF outer, float radius, float thickness, Rgba colour, int layer)
    {
        var inner = outer.Inflate(-thickness);
        if (inner.W <= 0 || inner.H <= 0)
        {
            RoundedRect(f, outer, radius, colour, layer);
            return;
        }

        var o = Perimeter(outer, radius);
        var n = Perimeter(inner, MathF.Max(0, radius - thickness));
        int count = o.Count;
        var vertices = new Vertex2D[count * 2];
        for (int i = 0; i < count; i++)
        {
            vertices[2 * i] = V(f.Screen(o[i].X, o[i].Y));
            vertices[2 * i + 1] = V(f.Screen(n[i].X, n[i].Y));
        }

        var indices = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            int a = 2 * i, b = 2 * i + 1, c = 2 * ((i + 1) % count), d = 2 * ((i + 1) % count) + 1;
            indices[6 * i] = a;
            indices[6 * i + 1] = b;
            indices[6 * i + 2] = c;
            indices[6 * i + 3] = c;
            indices[6 * i + 4] = b;
            indices[6 * i + 5] = d;
        }

        Submit(f, FillType.Coloured, vertices, indices, colour, layer);
    }
}
