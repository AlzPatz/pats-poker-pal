using PatsPokerPal.Engine;

namespace PatsPokerPal.Engine.Tests;

public class RangeTests
{
    [Fact]
    public void There_are_169_classes_with_1326_combos()
    {
        var all = HandClass.All;
        Assert.Equal(169, all.Length);
        Assert.Equal(1326, all.Sum(h => h.Combos));
        // 13 pairs x 6, 78 suited classes x 4, 78 offsuit classes x 12: 78 + 312 + 936 = 1326.
        Assert.Equal(13, all.Count(h => h.Kind == HandClassKind.Pair));
        Assert.Equal(78, all.Count(h => h.Kind == HandClassKind.Suited));
        Assert.Equal(78, all.Count(h => h.Kind == HandClassKind.Offsuit));
        Assert.Equal(78, all.Where(h => h.Kind == HandClassKind.Pair).Sum(h => h.Combos));
        Assert.Equal(312, all.Where(h => h.Kind == HandClassKind.Suited).Sum(h => h.Combos));
        Assert.Equal(936, all.Where(h => h.Kind == HandClassKind.Offsuit).Sum(h => h.Combos));
        Assert.Equal(169, all.Distinct().Count());

        for (int i = 0; i < all.Length; i++)
        {
            var hand = all[i];
            Assert.Equal(i, hand.Index);
            Assert.Equal(hand, HandClass.Parse(hand.Name));
            Assert.Equal(hand, HandClass.Parse(hand.Name.ToLowerInvariant()));
            Assert.Equal(hand.Name, hand.ToString());

            var combos = hand.Combinations().ToList();
            Assert.Equal(hand.Combos, combos.Count);
            Assert.Equal(hand.Combos, combos.Select(c => Key(c.Item1, c.Item2)).Distinct().Count());
        }

        Assert.Equal(6, HandClass.Parse("AA").Combos);
        Assert.Equal(4, HandClass.Parse("AKs").Combos);
        Assert.Equal(12, HandClass.Parse("AKo").Combos);
        Assert.Equal("T9s", HandClass.Parse("t9S").Name);
    }

    [Theory]
    [InlineData("AK")]
    [InlineData("AKx")]
    [InlineData("AAs")]
    [InlineData("ZZ")]
    [InlineData("A")]
    [InlineData("10s")]
    public void Bad_hand_class_text_is_rejected(string text)
    {
        Assert.False(HandClass.TryParse(text, out _));
        Assert.Throws<FormatException>(() => HandClass.Parse(text));
    }

    [Fact]
    public void Of_maps_every_card_pair_to_the_class_that_holds_it()
    {
        var seen = new Dictionary<HandClass, int>();
        var deck = Deck.All;
        for (int i = 0; i < deck.Length; i++)
        {
            for (int j = i + 1; j < deck.Length; j++)
            {
                var hand = HandClass.Of(deck[i], deck[j]);
                Assert.Equal(hand, HandClass.Of(deck[j], deck[i]));
                int key = Key(deck[i], deck[j]);
                Assert.True(hand.Combinations().Any(c => Key(c.Item1, c.Item2) == key), $"{deck[i]} {deck[j]} not in {hand}");
                seen[hand] = seen.GetValueOrDefault(hand) + 1;
            }
        }

        Assert.Equal(169, seen.Count);
        foreach (var (hand, count) in seen)
        {
            Assert.Equal(hand.Combos, count);
        }
    }

    [Fact]
    public void Grid_maps_the_169_classes_one_to_one()
    {
        var cells = new HashSet<(int, int)>();
        foreach (var hand in HandClass.All)
        {
            var (row, column) = hand.GridCell;
            Assert.InRange(row, 0, 12);
            Assert.InRange(column, 0, 12);
            Assert.Equal(hand, HandClass.FromGrid(row, column));
            Assert.True(cells.Add((row, column)), $"{hand} shares a cell");

            switch (hand.Kind)
            {
                case HandClassKind.Pair:
                    Assert.Equal(row, column);
                    break;
                case HandClassKind.Suited:
                    Assert.True(row < column, $"{hand} should be above the diagonal");
                    break;
                default:
                    Assert.True(row > column, $"{hand} should be below the diagonal");
                    break;
            }
        }

        Assert.Equal(169, cells.Count);

        var fromCells = new HashSet<HandClass>();
        for (int row = 0; row < 13; row++)
        {
            for (int column = 0; column < 13; column++)
            {
                var hand = HandClass.FromGrid(row, column);
                Assert.True(fromCells.Add(hand));
                Assert.Equal(row, hand.GridCell.Row);
                Assert.Equal(column, hand.GridCell.Column);
            }
        }

        AssertCell("AA", 0, 0);
        AssertCell("AKs", 0, 1);
        AssertCell("AKo", 1, 0);
        AssertCell("22", 12, 12);
        AssertCell("32s", 11, 12);
        AssertCell("32o", 12, 11);
    }

    [Fact]
    public void Mock_tight_shorthand_is_128_combos_and_formats_back()
    {
        const string text = "77+ ATs+ KTs+ QJs AJo+ KQo";
        var range = Range.Parse(text);
        Assert.Equal(128, range.Combos);
        Assert.Equal(9.65, Math.Round(range.Percent, 2));
        Assert.Equal(text, range.Format());
        Assert.Equal(text, range.ToString());
        Assert.True(range.Contains(HandClass.Parse("77")));
        Assert.True(range.Contains(HandClass.Parse("AA")));
        Assert.False(range.Contains(HandClass.Parse("66")));
        Assert.True(range.Contains(HandClass.Parse("KTs")));
        Assert.False(range.Contains(HandClass.Parse("KTo")));
        Assert.False(range.IsAnyTwo);
        Assert.False(range.IsEmpty);
    }

    [Fact]
    public void Any_is_every_combo()
    {
        var any = Range.Parse("any");
        Assert.Equal(1326, any.Combos);
        Assert.Equal(100, any.Percent);
        Assert.True(any.IsAnyTwo);
        Assert.Equal(169, any.ClassCount);
        Assert.Equal("any", any.Format());
        Assert.Equal(Range.AnyTwo, any);
        Assert.Equal(1326, any.Combinations().Count());
        Assert.Equal(Range.AnyTwo, Range.Parse("ANY"));
    }

    [Fact]
    public void Dash_runs_parse_and_format_back()
    {
        var range = Range.Parse("A5s-A2s");
        Assert.Equal(4, range.ClassCount);
        Assert.Equal(16, range.Combos);
        Assert.Equal("A5s-A2s", range.Format());
        Assert.Equal(range, Range.Parse("a2s-a5s"));

        Assert.Equal("99-77", Range.Parse("77-99").Format());
        Assert.Equal("AKs AKo", Range.Parse("AK").Format());
        Assert.Equal("KTs+", Range.Parse("KTs KJs KQs").Format());
        Assert.Equal("", Range.Empty.Format());
        Assert.True(Range.Empty.IsEmpty);
    }

    [Theory]
    [InlineData("77+ ATs+ KTs+ QJs AJo+ KQo")]
    [InlineData("A5s-A2s")]
    [InlineData("22+, AK, KQs, 76s, T9o-T6o")]
    [InlineData("QQ+ AQs+ AKo")]
    [InlineData("JJ+ AKs")]
    [InlineData("88-55 K9s+ J8o J7o 32s")]
    [InlineData("any")]
    [InlineData("")]
    public void Parse_format_parse_keeps_the_class_set(string text)
    {
        var range = Range.Parse(text);
        var again = Range.Parse(range.Format());
        Assert.Equal(range, again);
        Assert.Equal(Names(range), Names(again));
        Assert.Equal(range.Format(), again.Format());
    }

    [Theory]
    [InlineData("AKx")]
    [InlineData("ZZ")]
    [InlineData("77++")]
    [InlineData("AKs-QJs")]
    [InlineData("AKs-AQo")]
    [InlineData("77-AKs")]
    [InlineData("A")]
    public void Invalid_tokens_throw(string text)
    {
        Assert.False(Range.TryParse(text, out _));
        Assert.Throws<FormatException>(() => Range.Parse(text));
    }

    [Fact]
    public void Range_editing_is_immutable()
    {
        var aces = HandClass.Parse("AA");
        var range = Range.Empty.With(aces);
        Assert.True(range.Contains(aces));
        Assert.False(Range.Empty.Contains(aces));
        Assert.Equal(6, range.Combos);
        Assert.Equal(Range.Empty, range.Toggle(aces));
        Assert.Equal(Range.Empty, range.Without(aces));
        Assert.Equal(range, Range.Of(new[] { aces }));
    }

    [Fact]
    public void Preflop_order_is_embedded_with_169_rows()
    {
        var hands = PreflopOrder.Hands;
        Assert.Equal(169, hands.Count);
        Assert.Equal(1326, hands.Sum(h => h.Combos));
        Assert.Equal("AA", hands[0].Hand.Name);
        Assert.Equal(0.45, hands[0].CumulativePercent);
        Assert.Equal("32o", hands[168].Hand.Name);
        Assert.Equal(100.00, hands[168].CumulativePercent);
        Assert.Equal(169, hands.Select(h => h.Hand).Distinct().Count());
        Assert.Equal(0, PreflopOrder.Position(HandClass.Parse("AA")));
        Assert.Equal(168, PreflopOrder.Position(HandClass.Parse("32o")));
    }

    [Theory]
    [InlineData("Any two", 100.0, 1326)]
    [InlineData("Loose 40%", 40.0, 532)]
    [InlineData("Standard 25%", 25.0, 334)]
    [InlineData("Tight 10%", 10.0, 134)]
    public void Presets_follow_the_table_and_hit_their_targets(string name, double target, int combos)
    {
        var range = Range.Preset(name);
        Assert.Equal(combos, range.Combos);
        Assert.Same(range, Range.Preset(name.ToUpperInvariant()));
        Assert.Same(range, Range.Preset("  " + name + " "));

        // Prefix of the table: the included classes are exactly positions 0 .. count-1.
        int lastIncluded = range.Classes.Max(h => PreflopOrder.Position(h));
        Assert.Equal(range.ClassCount - 1, lastIncluded);
        foreach (var hand in HandClass.All.Where(h => !range.Contains(h)))
        {
            Assert.True(PreflopOrder.Position(hand) > lastIncluded, $"{name} leaves out {hand} but keeps weaker hands");
        }

        // Within one hand class of the target: the last included class's share of 1326.
        var last = PreflopOrder.Hands[lastIncluded];
        double share = last.Combos * 100.0 / 1326;
        Assert.True(Math.Abs(range.Percent - target) <= share, $"{name}: {range.Percent}% vs {target}%");
    }

    [Fact]
    public void Preset_names_and_tight_contents()
    {
        Assert.Equal("Any two|Loose 40%|Standard 25%|Tight 10%", string.Join("|", Range.PresetNames));
        Assert.True(Range.Preset("Any two").IsAnyTwo);
        Assert.Equal(100, Range.Preset("Any two").Percent);

        var tight = Range.Preset("Tight 10%");
        Assert.True(tight.Contains(HandClass.Parse("AA")));
        Assert.True(tight.Contains(HandClass.Parse("KK")));
        Assert.True(tight.Contains(HandClass.Parse("AKs")));
        Assert.True(tight.Contains(HandClass.Parse("A8s")));
        Assert.False(tight.Contains(HandClass.Parse("KTs")));
        Assert.Equal(10.11, Math.Round(tight.Percent, 2));
        Assert.Equal(25.19, Math.Round(Range.Preset("Standard 25%").Percent, 2));
        Assert.Equal(40.12, Math.Round(Range.Preset("Loose 40%").Percent, 2));

        Assert.Throws<ArgumentException>(() => Range.Preset("Medium 30%"));
    }

    [Theory]
    [InlineData("Any two", Range.FeelAnyTwo, 1326, 100.0)]
    [InlineData("Loose 40%", Range.FeelLoose, 518, 39.06)]
    [InlineData("Standard 25%", Range.FeelStandard, 326, 24.59)]
    [InlineData("Tight 10%", Range.FeelTight, 128, 9.65)]
    public void Feel_presets_are_the_fixed_strings_with_their_combo_counts(string name, string feel, int combos, double percent)
    {
        var range = Range.Preset(name, PresetStyle.Feel);
        Assert.Equal(combos, range.Combos);
        Assert.Equal(percent, Math.Round(range.Percent, 2));
        Assert.Equal(Range.Parse(feel), range);
        Assert.Same(range, Range.Preset(name, PresetStyle.Feel));
        Assert.Same(range, Range.Preset(name.ToUpperInvariant(), PresetStyle.Feel));

        // The default style is Odds, unchanged.
        Assert.Same(Range.Preset(name), Range.Preset(name, PresetStyle.Odds));
        if (name != "Any two")
        {
            Assert.NotEqual(Range.Preset(name, PresetStyle.Odds), range);
        }
    }

    [Fact]
    public void Feel_strings_are_exactly_the_tickets()
    {
        Assert.Equal("any", Range.FeelAnyTwo);
        Assert.Equal("22+ A2s+ K5s+ Q7s+ J7s+ T7s+ 97s+ 86s+ 75s+ 64s+ 54s A2o+ K9o+ Q9o+ J9o+ T9o 98o", Range.FeelLoose);
        Assert.Equal("22+ A2s+ K9s+ Q9s+ J9s+ T9s 98s 87s 76s 65s A8o+ KTo+ QTo+ JTo", Range.FeelStandard);
        Assert.Equal("77+ ATs+ KTs+ QJs AJo+ KQo", Range.FeelTight);
        Assert.Equal(PresetStyle.Odds, default(PresetStyle));
        Assert.Throws<ArgumentException>(() => Range.Preset("Medium 30%", PresetStyle.Feel));
    }

    private static void AssertCell(string hand, int row, int column)
    {
        var cell = HandClass.Parse(hand).GridCell;
        Assert.Equal(row, cell.Row);
        Assert.Equal(column, cell.Column);
        Assert.Equal(hand, HandClass.FromGrid(row, column).Name);
    }

    private static string Names(Range range) => string.Join(",", range.Classes.Select(c => c.Name));

    private static int Key(Card a, Card b) => Math.Min(a.Index, b.Index) * 52 + Math.Max(a.Index, b.Index);
}
