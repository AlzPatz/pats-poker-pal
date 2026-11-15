namespace PatsPokerPal.App.Ui;

/// <summary>A rectangle in virtual px (top-left origin, y down).</summary>
public readonly record struct RectF(float X, float Y, float W, float H)
{
    public float Right => X + W;

    public float Bottom => Y + H;

    public float CentreX => X + W / 2f;

    public float CentreY => Y + H / 2f;

    public RectF Inflate(float d) => new(X - d, Y - d, W + 2 * d, H + 2 * d);

    public RectF Offset(float dx, float dy) => new(X + dx, Y + dy, W, H);
}

/// <summary>
/// The single layout table, in the 1280×800 virtual space, derived from the mock's CSS (docs/ui-mock/index.html).
/// Positions follow the plan's convention: a panel's content starts 16 px (its padding) inside its edge, and its
/// 1 px border is drawn inside the panel rect. The renderer and the tests both read this table.
/// </summary>
public static class Layout
{
    // ---- frame ----
    public static readonly RectF TopBar = new(0, 0, 1280, 56);
    public static readonly RectF DealPanel = new(20, 72, 736, 342);
    public static readonly RectF DeckPanel = new(20, 430, 736, 348);
    public static readonly RectF OddsPanel = new(776, 72, 484, 708);

    public const float PanelPadding = 16;
    public const float PanelRadius = 12;
    public const float TopBarPaddingX = 20;
    public const float TopBarGap = 16;

    /// <summary>Content right edge of the left column's panels (20 + 736 − 16).</summary>
    public const float LeftInnerRight = 740;

    public const float LeftInnerX = 36;

    // ---- slots (index order: You1, You2, Known1, Known2, Flop1..3, Turn, River) ----
    public const float SlotWidth = 72;
    public const float SlotHeight = 100;
    public const float SlotRadius = 8;
    public const float SlotGap = 8;

    public static readonly RectF[] Slots =
    [
        new(36, 116, SlotWidth, SlotHeight),
        new(116, 116, SlotWidth, SlotHeight),
        new(229, 116, SlotWidth, SlotHeight),
        new(309, 116, SlotWidth, SlotHeight),
        new(36, 298, SlotWidth, SlotHeight),
        new(116, 298, SlotWidth, SlotHeight),
        new(196, 298, SlotWidth, SlotHeight),
        new(292, 298, SlotWidth, SlotHeight),
        new(388, 298, SlotWidth, SlotHeight),
    ];

    /// <summary>Selection ring: 2 px accent ring 5 px outside the slot (r12), and a 4 px glow outside that.</summary>
    public const float SelectionRingOutset = 5;
    public const float SelectionRingThickness = 2;
    public const float SelectionRingRadius = 12;
    public const float SelectionGlowWidth = 4;

    // ---- deal panel rows ----
    /// <summary>Group label rows ("YOU", "KNOWN HAND", "RANDOM OPPONENTS"), 20 tall.</summary>
    public const float GroupLabelY = 88;
    public const float GroupLabelHeight = 20;

    /// <summary>Vertical separators in row 1 (1 px, from the label top to the slot bottom).</summary>
    public const float SeparatorTop = 88;
    public const float SeparatorBottom = 216;

    /// <summary>Against you / With you segmented buttons, right of the known slots.</summary>
    public const float SegmentX = 393;
    public const float SegmentWidth = 112;
    public const float SegmentHeight = 46;
    public const float SegmentGap = 4;

    /// <summary>Known-hand group right edge when it is on (slots + 12 + segmented) and off (268 wide).</summary>
    public const float KnownGroupRightOn = 505;
    public const float KnownGroupRightOff = 497;

    public const float SwitchWidth = 30;
    public const float SwitchHeight = 18;

    /// <summary>Random-opponents group: 196 wide, starting 41 px after the known group (20 + 1 + 20).</summary>
    public const float OpponentGroupWidth = 196;
    public const float StepperButton = 36;
    public const float StepperCountWidth = 52;
    public const float StepperGap = 4;
    public const float StepperY = 116;
    public const float PipY = 164;
    public const float PipSize = 14;
    public const float PipPitch = 20;
    public const float OpponentNoteY = 186;

    /// <summary>"They play" range strip: preset pills, Edit/Custom, and the Bluffing slider.</summary>
    public const float RangeBarY = 230;
    public const float RangeBarHeight = 32;

    /// <summary>Bluffing slider track width (index.html .slider) and its step in percent.</summary>
    public const float BluffSliderWidth = 96;
    public const int BluffStep = 5;

    /// <summary>Board row: caps labels at 274, slots at 298.</summary>
    public const float BoardLabelY = 274;

    /// <summary>
    /// Clear buttons (clear-mock shape.md): the CLEAR caps label on the board label row, three 84×36 Default buttons
    /// (Card, Board, All) on the slot top at x 480 / 568 / 656 (gap 4, right edge 740) and their key hints at 338.
    /// </summary>
    public const float ClearLabelY = 274;
    public const float ClearRowY = 298;
    public const float ClearButtonWidth = 84;
    public const float ClearButtonHeight = 36;
    public const float ClearButtonGap = 4;
    public const float ClearHintY = 338;

    /// <summary>Ghost button height (the range editor's Done) and the warn line (260 wide, bottom 398).</summary>
    public const float GhostButtonHeight = 32;
    public static readonly RectF WarnLine = new(480, 366, 260, 32);

    // ---- deck panel ----
    public const float DeckHeadY = 446;
    public const float DeckHeadHeight = 36;
    public const float DeckGridX = 36;
    public const float DeckGridY = 494;
    public const float DeckCellWidth = 50;
    public const float DeckCellHeight = 64;
    public const float DeckCellGap = 4;
    public const float DeckCellRadius = 6;
    public const float DeckPitchX = DeckCellWidth + DeckCellGap;
    public const float DeckPitchY = DeckCellHeight + DeckCellGap;
    public const float DeckGridWidth = 13 * DeckCellWidth + 12 * DeckCellGap;
    public const float DeckGridHeight = 4 * DeckCellHeight + 3 * DeckCellGap;

    /// <summary>Deck cell for row (0..3 = ♠ ♥ ♦ ♣) and column (0..12 = A → 2).</summary>
    public static RectF DeckCell(int row, int column) =>
        new(DeckGridX + column * DeckPitchX, DeckGridY + row * DeckPitchY, DeckCellWidth, DeckCellHeight);

    // ---- range editor (Opponent range tab, in place of the deck; index.html .rgrid/.rside) ----
    public const float RangeGridX = 36;
    public const float RangeGridY = 494;
    public const float RangeCellWidth = 36;
    public const float RangeCellHeight = 16;
    public const float RangeCellGap = 2;
    public const float RangeCellRadius = 3;

    /// <summary>13×13 grid: 13·36 + 12·2 = 492 wide, 13·16 + 12·2 = 232 tall.</summary>
    public const float RangeGridWidth = 13 * RangeCellWidth + 12 * RangeCellGap;
    public const float RangeGridHeight = 13 * RangeCellHeight + 12 * RangeCellGap;

    /// <summary>Side column (count, note, presets, bluff note): 16 px right of the grid, to the panel's content edge.</summary>
    public const float RangeSideX = RangeGridX + RangeGridWidth + 16;
    public const float RangeSideWidth = LeftInnerRight - RangeSideX;

    /// <summary>Range grid cell for row and column 0..12 = A → 2 (HandClass.FromGrid: pairs on the diagonal).</summary>
    public static RectF RangeCell(int row, int column) =>
        new(RangeGridX + column * (RangeCellWidth + RangeCellGap), RangeGridY + row * (RangeCellHeight + RangeCellGap),
            RangeCellWidth, RangeCellHeight);

    // ---- odds panel ----
    public const float OddsInnerX = 792;
    public const float OddsInnerWidth = 452;
    public const float OddsInnerRight = OddsInnerX + OddsInnerWidth;
    public const float OddsTop = 88;

    /// <summary>Panel padding-bottom is 12 in the odds panel (".res").</summary>
    public const float OddsInnerBottom = 768;

    public const float OddsHeadHeight = 20;
    public const float OddsHeadGap = 8;

    /// <summary>First equity block's top (res-head 20 + 8).</summary>
    public const float FirstBlockY = OddsTop + OddsHeadHeight + OddsHeadGap;

    public const float BlockRadius = 10;
    public const float BlockRule = 3;
    public const float BlockPadTop = 12;
    public const float BlockPadX = 14;
    public const float BlockPadBottom = 10;
    public const float BlockGap = 8;
    public const float BlockContentX = OddsInnerX + BlockRule + BlockPadX;

    /// <summary>Right edge of an equity block's content (1244 − 14): the headline group is right-aligned here.</summary>
    public const float HeadlineRight = OddsInnerRight - BlockPadX;

    /// <summary>Top of the headline value's 44 px line box in the first block (block top + 12 padding).</summary>
    public const float HeadlineTop = FirstBlockY + BlockPadTop;

    public const float HeadlineLine = 44;
    public const float SecondaryLine = 28;
    public const float MadeLineGap = 2;
    public const float MadeLine = 16;
    public const float BarGap = 8;
    public const float BarHeight = 8;
    public const float LegendGap = 6;
    public const float LegendLine = 16;

    /// <summary>Dual equity (a range is set): the caption line over each number, and the "vs any two" value line
    /// (index.html .alt .k 11/14, .alt .av 20/26).</summary>
    public const float DualCaptionLine = 14;
    public const float AltValueLine = 26;

    /// <summary>.alt: padding-right 14, 1 px border-right, margin-right 2; the headline group's margin-left 14.</summary>
    public const float AltPadRight = 14;
    public const float AltMarginRight = 2;
    public const float DualGroupGap = 14;

    /// <summary>After the last block's 8 px margin: the table wrapper's margin-top 4 plus table.cats margin-top 4.</summary>
    public const float TableGap = 8;
    public const float TableHeaderHeight = 26;
    public const float RowHeightSingle = 30;
    public const float RowHeightHeadsUp = 28;
    public const float RowHeightPartner = 22;
    public const float MostLikelyRowHeight = 28;
    public const float CellPadX = 6;

    public const float FooterHeight = 45;
    public const float FooterTop = OddsInnerBottom - FooterHeight;
    public const float FooterGap = 8;

    /// <summary>One of the footer's three equal columns: (inner width − two gaps) / 3.</summary>
    public const float FooterColumnWidth = (OddsInnerWidth - 2 * FooterGap) / 3f;

    public static float FooterColumnX(int i) => OddsInnerX + i * (FooterColumnWidth + FooterGap);

    /// <summary>Category table row height per mode (index.html catTable: 30, heads-up 28, partner 22).</summary>
    public static float CategoryRowHeight(bool knownOn, bool withPartner) =>
        knownOn ? (withPartner ? RowHeightPartner : RowHeightHeadsUp) : RowHeightSingle;

    /// <summary>
    /// Column widths for the category table, as a CSS auto table lays them out: every column gets its
    /// max-content width, and the spare width is shared in proportion to those widths.
    /// </summary>
    public static float[] CategoryColumns(IReadOnlyList<float> maxContentWidths, float tableWidth = OddsInnerWidth)
    {
        float sum = 0;
        foreach (float w in maxContentWidths)
        {
            sum += w;
        }

        var result = new float[maxContentWidths.Count];
        float spare = tableWidth - sum;
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = sum > 0
                ? maxContentWidths[i] + (spare > 0 ? spare * maxContentWidths[i] / sum : 0)
                : tableWidth / result.Length;
        }

        if (spare < 0 && sum > 0)
        {
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = maxContentWidths[i] * tableWidth / sum;
            }
        }

        return result;
    }
}
