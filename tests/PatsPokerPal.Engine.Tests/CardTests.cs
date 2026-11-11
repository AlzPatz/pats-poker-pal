using PatsPokerPal.Engine;

namespace PatsPokerPal.Engine.Tests;

public class CardTests
{
    [Theory]
    [InlineData("As", 14, Suit.Spades)]
    [InlineData("Td", 10, Suit.Diamonds)]
    [InlineData("2c", 2, Suit.Clubs)]
    [InlineData("Kh", 13, Suit.Hearts)]
    public void Parse_reads_rank_and_suit(string text, int rank, Suit suit)
    {
        var card = Card.Parse(text);
        Assert.Equal(rank, card.Rank);
        Assert.Equal(suit, card.Suit);
        Assert.Equal(text, card.ToString());
    }

    [Fact]
    public void Every_card_round_trips_through_text_and_index()
    {
        foreach (var card in Deck.All)
        {
            Assert.Equal(card, Card.Parse(card.ToString()));
            Assert.Equal(card, Card.FromIndex(card.Index));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(15)]
    [InlineData(0)]
    public void Rank_outside_two_to_fourteen_throws(int rank)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Card(rank, Suit.Spades));
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("1s")]
    [InlineData("Ax")]
    [InlineData("10s")]
    public void TryParse_rejects_bad_text(string text)
    {
        Assert.False(Card.TryParse(text, out _));
    }

    [Fact]
    public void Deck_has_52_distinct_cards()
    {
        Assert.Equal(52, Deck.All.Length);
        Assert.Equal(52, Deck.All.Select(c => c.Index).Distinct().Count());
        Assert.All(Deck.All, c => Assert.InRange(c.Rank, 2, 14));
    }

    [Fact]
    public void Remaining_excludes_used_cards()
    {
        var used = Card.ParseMany("As Kd 2c");
        var remaining = Deck.Remaining(used);
        Assert.Equal(49, remaining.Length);
        foreach (var card in used)
        {
            Assert.True(Array.IndexOf(remaining, card) < 0, $"{card} should not remain");
        }
    }
}
