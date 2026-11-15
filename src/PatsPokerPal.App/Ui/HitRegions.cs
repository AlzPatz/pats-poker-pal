namespace PatsPokerPal.App.Ui;

/// <summary>What a pointer can land on (design notes, "Hit-testing is plain rectangles").</summary>
public enum HitKind
{
    None,
    Slot,
    SlotClear,
    DeckCard,
    KnownSwitch,
    AddKnown,
    Against,
    With,
    OpponentMinus,
    OpponentPlus,
    Pip,
    RunStop,
    ClearCard,
    ClearBoard,
    ClearAll,
    RangePreset,
    RangeTab,
    DeckTab,
    RangeCell,
    BluffSlider,
    PresetStyle,
}

/// <summary>
/// A hit: the kind and, where it matters, an index (slot index for <see cref="HitKind.Slot"/> and
/// <see cref="HitKind.SlotClear"/>, <c>Card.Index</c> for <see cref="HitKind.DeckCard"/>, pip number 1..9 for
/// <see cref="HitKind.Pip"/>, the position in <c>Range.PresetNames</c> 0..3 for <see cref="HitKind.RangePreset"/>,
/// <c>HandClass.Index</c> 0..168 for <see cref="HitKind.RangeCell"/>, the bluff percent a slider band stands
/// for, 0, 5, …, 100, for <see cref="HitKind.BluffSlider"/>, and the switch segment for
/// <see cref="HitKind.PresetStyle"/>, 0 = Odds, 1 = Feel).
/// </summary>
public readonly record struct HitTarget(HitKind Kind, int Index = 0)
{
    public static readonly HitTarget None = new(HitKind.None);
}

/// <summary>A clickable rectangle in the 1280×800 virtual space.</summary>
public sealed record HitRegion(HitTarget Target, RectF Rect)
{
    /// <summary>Half-open containment: left/top edges are inside, right/bottom edges are not.</summary>
    public bool Contains(float x, float y) => x >= Rect.X && x < Rect.Right && y >= Rect.Y && y < Rect.Bottom;
}

/// <summary>One built frame: the draw ops and the hit regions recorded where the widgets were drawn.</summary>
public sealed record Scene(IReadOnlyList<DrawOp> Ops, IReadOnlyList<HitRegion> Hits)
{
    /// <summary>
    /// The target under a virtual point: the last region containing it (regions are recorded in draw order, so the
    /// widget drawn on top wins, e.g. a slot's ✕ over the slot), or <see cref="HitTarget.None"/>.
    /// </summary>
    public HitTarget HitAt(float vx, float vy)
    {
        for (int i = Hits.Count - 1; i >= 0; i--)
        {
            if (Hits[i].Contains(vx, vy))
            {
                return Hits[i].Target;
            }
        }

        return HitTarget.None;
    }
}
