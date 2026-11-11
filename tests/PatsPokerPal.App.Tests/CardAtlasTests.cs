using PatsPokerPal.App.Ui;
using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Tests;

public class CardAtlasTests
{
    private static IEnumerable<Card> AllCards() => Enumerable.Range(0, 52).Select(Card.FromIndex);

    private static void AssertCell(CardAtlas atlas, string key, int w, int h)
    {
        Assert.True(atlas.TryGet(key, out var r), "missing " + key);
        Assert.Equal(w, r.W);
        Assert.Equal(h, r.H);
    }

    [Fact]
    public void Cards_json_parses_as_a_2048_atlas()
    {
        var atlas = RepoPaths.LoadedAtlas;
        Assert.Equal(2048, atlas.Width);
        Assert.Equal(2048, atlas.Height);
    }

    [Fact]
    public void Every_card_has_a_slot_deck_and_mini_face_of_the_baked_size()
    {
        var atlas = RepoPaths.LoadedAtlas;
        foreach (var card in AllCards())
        {
            AssertCell(atlas, CardAtlas.Slot(card), 144, 200);
            AssertCell(atlas, CardAtlas.Deck(card), 100, 128);
            AssertCell(atlas, CardAtlas.Mini(card), 52, 40);
        }
    }

    [Fact]
    public void Back_placeholders_empty_slots_and_suit_glyphs_exist()
    {
        var atlas = RepoPaths.LoadedAtlas;
        AssertCell(atlas, CardAtlas.Back, 144, 200);
        AssertCell(atlas, CardAtlas.SlotEmpty, 144, 200);
        AssertCell(atlas, CardAtlas.SlotEmptyHover, 144, 200);
        AssertCell(atlas, CardAtlas.MiniUnknown, 52, 40);
        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            foreach (int px in CardAtlas.SuitSizes)
            {
                AssertCell(atlas, CardAtlas.SuitKey(suit, px), 2 * px, 2 * px);
                AssertCell(atlas, CardAtlas.SuitMaskKey(suit, px), 2 * px, 2 * px);
            }
        }
    }

    [Fact]
    public void Every_rect_lies_inside_the_atlas()
    {
        var atlas = RepoPaths.LoadedAtlas;
        // 52 faces × slot/deck/mini, 4 extras (back, slot_empty, slot_empty_hover, mini/q), suit + suitmask × 4 suits × 5 sizes = 200.
        Assert.Equal(52 * 3 + 4 + 2 * 4 * 5, atlas.Cells.Count);
        foreach (var (key, r) in atlas.Cells)
        {
            Assert.True(r.X >= 0 && r.Y >= 0 && r.W > 0 && r.H > 0, key);
            Assert.True(r.X + r.W <= CardAtlas.AtlasSize && r.Y + r.H <= CardAtlas.AtlasSize, key);
        }
    }

    [Fact]
    public void Keys_use_rank_letters_with_T_for_ten_and_suit_letters()
    {
        Assert.Equal("slot/Ts", CardAtlas.Slot(Card.Parse("Ts")));
        Assert.Equal("deck/Ah", CardAtlas.Deck(Card.Parse("Ah")));
        Assert.Equal("mini/2c", CardAtlas.Mini(Card.Parse("2c")));
        Assert.Equal("suit/d/20", CardAtlas.SuitKey(Suit.Diamonds, 20));
        Assert.Equal("suitmask/s/40", CardAtlas.SuitMaskKey(Suit.Spades, 40));
    }

    [Fact]
    public void Uvs_are_the_rect_over_the_atlas_size()
    {
        var atlas = RepoPaths.LoadedAtlas;
        var r = atlas["slot/As"];
        var (u0, v0, u1, v1) = atlas.Uv("slot/As");
        Assert.Equal(r.X / 2048f, u0, 6);
        Assert.Equal(r.Y / 2048f, v0, 6);
        Assert.Equal((r.X + r.W) / 2048f, u1, 6);
        Assert.Equal((r.Y + r.H) / 2048f, v1, 6);
    }
}
