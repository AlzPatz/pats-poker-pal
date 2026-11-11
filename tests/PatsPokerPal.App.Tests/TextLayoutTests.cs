using PatsPokerPal.App.Ui;

namespace PatsPokerPal.App.Tests;

public class TextLayoutTests
{
    // A 10 px subfont: 'A' advances 6, 'V' 7, '?' 5, with an A→V kerning of −1.
    private const string TinyFont =
        "info face=\"tiny\" size=10 bold=0 italic=0 charset=\"\" unicode=1 padding=1,1,1,1 spacing=1,1\n" +
        "common lineHeight=14 base=11 scaleW=64 scaleH=64 pages=1 packed=0\n" +
        "page id=0 file=\"tiny_.png\"\n" +
        "chars count=3\n" +
        "char id=65 x=0 y=0 width=8 height=9 xoffset=-1 yoffset=2 xadvance=6 page=0 chnl=15\n" +
        "char id=86 x=9 y=0 width=9 height=9 xoffset=-1 yoffset=2 xadvance=7 page=0 chnl=15\n" +
        "char id=63 x=19 y=0 width=7 height=9 xoffset=-1 yoffset=2 xadvance=5 page=0 chnl=15\n" +
        "kernings count=1\n" +
        "kerning first=65 second=86 amount=-1\n";

    private static BitmapFontMetrics Tiny => BitmapFontMetrics.Parse(TinyFont);

    [Fact]
    public void Parser_reads_info_common_chars_and_kernings()
    {
        var f = Tiny;
        Assert.Equal(10, f.Size);
        Assert.Equal(14, f.LineHeight);
        Assert.Equal(11, f.Base);
        Assert.Equal(3, f.CharCount);
        Assert.Equal(6, f.Glyph('A').XAdvance);
        Assert.Equal(-1, f.Glyph('A').XOffset);
        Assert.Equal(2, f.Glyph('V').YOffset);
        Assert.Equal(-1, f.Kerning('A', 'V'));
        Assert.Equal(0, f.Kerning('V', 'A'));
    }

    [Fact]
    public void Measure_scales_advances_and_kerning_and_adds_tracking_after_every_glyph()
    {
        // At 20 px (k = 2): (6 + 7)·2 − 1·2 + 0.1·20·2 = 26 − 2 + 4 = 28.
        Assert.Equal(28f, TextLayout.Measure(Tiny, "AV", 20, 0.1f), 4);

        // Negative tracking (headline −0.02em) at 10 px: 6 + 7 − 1 − 0.2·2 = 11.6.
        Assert.Equal(11.6f, TextLayout.Measure(Tiny, "AV", 10, -0.02f), 4);

        // No tracking: plain advance + kerning.
        Assert.Equal(12f, TextLayout.Measure(Tiny, "AV", 10, 0f), 4);
    }

    [Fact]
    public void Unknown_characters_measure_as_question_mark()
    {
        Assert.Equal(5f, TextLayout.Measure(Tiny, "Z", 10, 0f), 4);
        Assert.Equal(TextLayout.Measure(Tiny, "?", 10, 0f), TextLayout.Measure(Tiny, "♥", 10, 0f), 4);
    }

    [Theory]
    [InlineData(Align.Left, 100f)]
    [InlineData(Align.Centre, 80f)]
    [InlineData(Align.Right, 60f)]
    public void AlignedX_anchors_left_centre_and_right(Align align, float expected)
    {
        Assert.Equal(expected, TextLayout.AlignedX(100, 40, align), 4);
    }

    [Theory]
    [InlineData(40f, 1.35f, 54f)]
    [InlineData(11f, 0.9f, 9.9f)]
    [InlineData(13f, 2f, 26f)]
    [InlineData(28f, 1f, 28f)]
    public void Requested_font_size_is_style_size_times_scale(float size, float scale, float expected)
    {
        Assert.Equal(expected, TextLayout.RequestedSize(size, scale), 3);
    }

    [Theory]
    [InlineData(12f, 12)]
    [InlineData(12.1f, 13)]
    [InlineData(15f, 17)]
    [InlineData(9.9f, 11)]
    [InlineData(30f, 20)]
    public void PickBaked_takes_the_smallest_size_at_or_above_the_request_else_the_largest(float requested, int expected)
    {
        var baked = new List<int> { 11, 12, 13, 14, 17, 18, 20 };
        Assert.Equal(expected, TextLayout.PickBaked(baked, requested));
    }

    [Fact]
    public void Snap_rounds_to_whole_pixels()
    {
        Assert.Equal(13f, TextLayout.Snap(12.5001f));
        Assert.Equal(12f, TextLayout.Snap(12.4f));
    }

    [Fact]
    public void Caps_roles_are_uppercased_and_tracked()
    {
        Assert.Equal("YOU", TextLayout.Prepare(Theme.Caps, "You"));
        Assert.Equal(0.08f, Theme.Caps.TrackingEm);
        Assert.Equal(0.06f, Theme.TableHead.TrackingEm);
        Assert.Equal(-0.02f, Theme.Headline.TrackingEm);
        Assert.Equal(-0.02f, Theme.UsedRank.TrackingEm);
        Assert.Equal("Pair", TextLayout.Prepare(Theme.Body13, "Pair"));
    }

    [Fact]
    public void The_multiplication_sign_and_small_triangle_are_drawn_as_real_glyphs()
    {
        // Every subfont carries × (U+00D7) and ▸ (U+25B8) since bc5b694, so Prepare no longer swaps × for x.
        Assert.Equal("2 × 3,120,000", TextLayout.Prepare(Theme.FooterValue, "2 × 3,120,000"));
        Assert.Equal("Monte Carlo ×2", TextLayout.Prepare(Theme.FooterMethod, "Monte Carlo ×2"));
        Assert.Equal("Edit ▸", TextLayout.Prepare(Theme.Medium12, "Edit ▸"));

        var families = FontNames.All.ToList();
        Assert.Contains(FontNames.Sans400, families);
        Assert.Contains(FontNames.Sans600, families);
        Assert.Contains(FontNames.Sans700, families);
        foreach (string family in families)
        {
            var subfonts = RepoPaths.LoadedFonts[family].Subfonts.ToList();
            Assert.NotEmpty(subfonts);
            foreach (var font in subfonts)
            {
                Assert.True(font.Has(0x00D7), $"{family} {font.Size} lacks U+00D7");
                Assert.True(font.Has(0x25B8), $"{family} {font.Size} lacks U+25B8");
            }
        }
    }

    [Fact]
    public void Line_box_centres_the_font_content_area()
    {
        // lineHeight 14 at 10 px in a 20 px line box: half-leading 3, baseline 3 + 11 = 14.
        Assert.Equal(3f, TextLayout.ContentTop(0, 20, Tiny, 10), 4);
        Assert.Equal(14f, TextLayout.Baseline(0, 20, Tiny, 10), 4);
        Assert.Equal(0f, TextLayout.LineTopForBaseline(14, 20, Tiny, 10), 4);
    }

    [Theory]
    [InlineData("pp_sans400", 18)]
    [InlineData("pp_sans600", 27)]
    [InlineData("pp_sans700", 13)]
    [InlineData("pp_mono500", 21)]
    [InlineData("pp_mono600", 30)]
    public void Fnt_parser_loads_every_baked_size_of_each_family(string family, int sizes)
    {
        var f = FontFamily.Load(RepoPaths.Fonts, family);
        Assert.Equal(sizes, f.BakedSizes.Count);
        foreach (var subfont in f.Subfonts)
        {
            Assert.Equal(110, subfont.CharCount); // 95 ASCII + 15 extras (× and ▸ added for the Odds/Feel polish)
            Assert.True(subfont.Has('×'));
            Assert.True(subfont.Has('▸'));
            Assert.True(subfont.LineHeight > 0);
            Assert.True(subfont.Base > 0 && subfont.Base <= subfont.LineHeight);
            Assert.True(subfont.Has('?'));
            Assert.True(subfont.Has('♠'));
        }

        Assert.Equal(f.BakedSizes.Count, f.BakedSizes.Distinct().Count());
        Assert.Equal(f.BakedSizes.Min(), f.PickBaked(1));
        Assert.Equal(f.BakedSizes.Max(), f.PickBaked(500));
    }

    [Fact]
    public void Subfont_size_matches_its_file_name_and_mono_digits_share_one_advance()
    {
        var set = RepoPaths.LoadedFonts;
        var mono = set[FontNames.Mono600].At(40);
        Assert.Equal(40, mono.Size);
        int advance = mono.Glyph('0').XAdvance;
        foreach (char c in "123456789.%")
        {
            Assert.Equal(advance, mono.Glyph(c).XAdvance);
        }

        Assert.Equal(13, set[FontNames.Sans400].At(13).Size);
        Assert.Equal(14, set[FontNames.Sans400].At(13.5f).Size); // smallest baked ≥ 13.5
    }

    [Fact]
    public void Every_theme_text_style_has_a_baked_size_up_to_scale_3()
    {
        var styles = typeof(Theme).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.FieldType == typeof(TextStyle))
            .Select(f => (f.Name, Style: (TextStyle)f.GetValue(null)!))
            .ToList();
        Assert.NotEmpty(styles);
        foreach (var (name, style) in styles)
        {
            int baked = RepoPaths.LoadedFonts[style.Family].PickBaked(3 * style.Size);
            Assert.True(baked >= 3 * style.Size, $"{name} ({style.Family} {style.Size}) at 3× picks {baked}");
        }
    }

    [Fact]
    public void Sans_fonts_carry_kerning_pairs()
    {
        var sans = RepoPaths.LoadedFonts[FontNames.Sans400].At(13);
        Assert.True(sans.KerningCount > 0);
    }
}
