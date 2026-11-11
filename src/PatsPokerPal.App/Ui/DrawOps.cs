namespace PatsPokerPal.App.Ui;

public enum Align
{
    Left,
    Centre,
    Right,
}

/// <summary>One thing to draw, in virtual px. Ops draw in list order within a layer; higher layers draw on top.</summary>
public abstract record DrawOp(int Layer);

/// <summary>A filled axis-aligned rectangle.</summary>
public sealed record RectOp(RectF Rect, Rgba Colour, int Layer = 0) : DrawOp(Layer);

/// <summary>A filled rounded rectangle (radius clamped to half the shorter side).</summary>
public sealed record RoundedRectOp(RectF Rect, float Radius, Rgba Colour, int Layer = 0) : DrawOp(Layer);

/// <summary>A rounded ring whose outer edge is <see cref="Rect"/>, <see cref="Thickness"/> px wide, drawn inwards.</summary>
public sealed record OutlineOp(RectF Rect, float Radius, float Thickness, Rgba Colour, int Layer = 0) : DrawOp(Layer);

/// <summary>An atlas sprite (key from cards.json) stretched over <see cref="Rect"/>, tinted (alpha in the tint).</summary>
public sealed record SpriteOp(string Key, RectF Rect, Rgba Tint, int Layer = 0) : DrawOp(Layer);

/// <summary>
/// A run of text. <see cref="X"/> is the anchor for <see cref="Align"/>; <see cref="Y"/> is the top of the CSS line
/// box of height <see cref="LineHeight"/>, and the glyphs are centred in it as CSS does (half-leading).
/// </summary>
public sealed record TextOp(TextStyle Style, string Text, float X, float Y, float LineHeight, Rgba Colour, Align Align, int Layer = 0)
    : DrawOp(Layer);
