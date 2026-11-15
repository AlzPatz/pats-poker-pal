using PatsPokerPal.App.Ui;

namespace PatsPokerPal.App.Tests;

/// <summary>The layout table against the mock's CSS geometry (docs/ui-mock/index.html, design-notes.md).</summary>
public class LayoutTests
{
    [Fact]
    public void Panels_match_the_mock()
    {
        Assert.Equal(new RectF(0, 0, 1280, 56), Layout.TopBar);
        Assert.Equal(new RectF(20, 72, 736, 342), Layout.DealPanel);
        Assert.Equal(new RectF(20, 430, 736, 348), Layout.DeckPanel);
        Assert.Equal(new RectF(776, 72, 484, 708), Layout.OddsPanel);

        // Columns 736 | 20 | 484 with 20 px sides; the deck panel sits 16 below the deal panel; 20 px bottom margin.
        Assert.Equal(Layout.DealPanel.Right + 20, Layout.OddsPanel.X);
        Assert.Equal(1260f, Layout.OddsPanel.Right);
        Assert.Equal(Layout.DealPanel.Bottom + 16, Layout.DeckPanel.Y);
        Assert.Equal(780f, Layout.OddsPanel.Bottom);
        Assert.True(Layout.DeckPanel.Bottom <= 780f);
    }

    [Fact]
    public void Clear_row_matches_the_clear_mock_and_the_warn_line_stays()
    {
        Assert.Equal(274f, Layout.ClearLabelY);
        Assert.Equal(298f, Layout.ClearRowY);
        Assert.Equal(84f, Layout.ClearButtonWidth);
        Assert.Equal(36f, Layout.ClearButtonHeight);
        Assert.Equal(4f, Layout.ClearButtonGap);
        Assert.Equal(338f, Layout.ClearHintY);
        Assert.Equal(32f, Layout.GhostButtonHeight);
        Assert.Equal(new RectF(480, 366, 260, 32), Layout.WarnLine);

        // Three buttons and two gaps fill 480..740; the hints (16 tall) end 12 above the warn line.
        Assert.Equal(Layout.WarnLine.X, Layout.LeftInnerRight - 3 * Layout.ClearButtonWidth - 2 * Layout.ClearButtonGap);
        Assert.Equal(Layout.WarnLine.Y - 12, Layout.ClearHintY + Theme.Kbd.LineHeight);
        Assert.Equal(Layout.BoardLabelY, Layout.ClearLabelY);
        Assert.Equal(Layout.Slots[ViewModel.Flop1].Y, Layout.ClearRowY);
    }

    [Fact]
    public void Every_slot_is_72_by_100_and_inside_the_deal_panel()
    {
        Assert.Equal(9, Layout.Slots.Length);
        foreach (var slot in Layout.Slots)
        {
            Assert.Equal(72f, slot.W);
            Assert.Equal(100f, slot.H);
            Assert.True(slot.X >= Layout.DealPanel.X + Layout.PanelPadding && slot.Right <= Layout.LeftInnerRight);
            Assert.True(slot.Y >= Layout.DealPanel.Y + Layout.PanelPadding && slot.Bottom <= Layout.DealPanel.Bottom - Layout.PanelPadding);
        }

        // Slot gap 8 within a group; board groups 24 apart.
        Assert.Equal(Layout.Slots[ViewModel.You1].Right + 8, Layout.Slots[ViewModel.You2].X);
        Assert.Equal(Layout.Slots[ViewModel.Known1].Right + 8, Layout.Slots[ViewModel.Known2].X);
        Assert.Equal(Layout.Slots[ViewModel.Flop2].Right + 8, Layout.Slots[ViewModel.Flop3].X);
        Assert.Equal(Layout.Slots[ViewModel.Flop3].Right + 24, Layout.Slots[ViewModel.Turn].X);
        Assert.Equal(Layout.Slots[ViewModel.Turn].Right + 24, Layout.Slots[ViewModel.River].X);
        Assert.Equal(new RectF(36, 116, 72, 100), Layout.Slots[ViewModel.You1]);
        Assert.Equal(new RectF(229, 116, 72, 100), Layout.Slots[ViewModel.Known1]);
        Assert.Equal(new RectF(36, 298, 72, 100), Layout.Slots[ViewModel.Flop1]);
    }

    [Fact]
    public void Deck_grid_is_13_by_4_cells_of_50_by_64_with_gap_4()
    {
        Assert.Equal(36f, Layout.DeckGridX);
        Assert.Equal(494f, Layout.DeckGridY);
        Assert.Equal(50f, Layout.DeckCellWidth);
        Assert.Equal(64f, Layout.DeckCellHeight);
        Assert.Equal(4f, Layout.DeckCellGap);
        Assert.Equal(54f, Layout.DeckPitchX);
        Assert.Equal(68f, Layout.DeckPitchY);
        Assert.Equal(698f, Layout.DeckGridWidth);
        Assert.Equal(268f, Layout.DeckGridHeight);
        Assert.Equal(new RectF(36, 494, 50, 64), Layout.DeckCell(0, 0));
        Assert.Equal(new RectF(36 + 12 * 54, 494 + 3 * 68, 50, 64), Layout.DeckCell(3, 12));
        Assert.Equal(Layout.DeckGridX + Layout.DeckGridWidth, Layout.DeckCell(3, 12).Right);
        Assert.Equal(Layout.DeckGridY + Layout.DeckGridHeight, Layout.DeckCell(3, 12).Bottom);
        Assert.True(Layout.DeckCell(3, 12).Bottom <= Layout.DeckPanel.Bottom - Layout.PanelPadding);
        Assert.True(Layout.DeckCell(3, 12).Right <= Layout.LeftInnerRight);
    }

    [Fact]
    public void Headline_equity_anchor_comes_from_the_table()
    {
        Assert.Equal(1230f, Layout.HeadlineRight);
        Assert.Equal(792f, Layout.OddsInnerX);
        Assert.Equal(452f, Layout.OddsInnerWidth);
        Assert.Equal(116f, Layout.FirstBlockY); // res-head 20 + 8 below the panel padding
        Assert.Equal(128f, Layout.HeadlineTop); // block padding-top 12
        Assert.Equal(44f, Layout.HeadlineLine);
    }

    [Fact]
    public void Headline_value_is_drawn_right_aligned_at_the_table_anchor()
    {
        var fonts = RepoPaths.LoadedFonts;
        var ops = new SceneBuilder(fonts).Build(BuiltStates.Get('c'));
        var headline = Assert.Single(ops.OfType<TextOp>(), t => t.Style == Theme.Headline);
        var margin = Assert.Single(ops.OfType<TextOp>(), t => t.Style == Theme.Margin);
        Assert.Equal("60.1%", headline.Text);
        Assert.Equal("±0", margin.Text);
        Assert.Equal(Align.Right, headline.Align);
        Assert.Equal(Layout.HeadlineTop, headline.Y);
        Assert.Equal(Layout.HeadlineLine, headline.LineHeight);
        Assert.Equal(Align.Right, margin.Align);
        Assert.Equal(Layout.HeadlineRight, margin.X);
        float marginWidth = TextLayout.Measure(fonts, Theme.Margin, margin.Text);
        Assert.Equal(Layout.HeadlineRight - 4 - marginWidth, headline.X, 3);
    }

    [Fact]
    public void Category_row_heights_follow_the_mode()
    {
        Assert.Equal(30f, Layout.CategoryRowHeight(knownOn: false, withPartner: false));
        Assert.Equal(28f, Layout.CategoryRowHeight(knownOn: true, withPartner: false));
        Assert.Equal(22f, Layout.CategoryRowHeight(knownOn: true, withPartner: true));
        Assert.Equal(28f, Layout.MostLikelyRowHeight);
    }

    [Fact]
    public void Category_columns_share_spare_width_in_proportion_like_a_css_auto_table()
    {
        var widths = Layout.CategoryColumns(new List<float> { 100, 50, 50 }, 400);
        Assert.Equal(200f, widths[0], 3);
        Assert.Equal(100f, widths[1], 3);
        Assert.Equal(100f, widths[2], 3);
    }

    [Fact]
    public void Footer_has_three_equal_columns_across_the_odds_panel()
    {
        Assert.Equal(792f, Layout.FooterColumnX(0), 3);
        Assert.Equal(792f + 436f / 3f + 8f, Layout.FooterColumnX(1), 3);
        Assert.Equal(792f + 2 * (436f / 3f + 8f), Layout.FooterColumnX(2), 3);
    }
}
