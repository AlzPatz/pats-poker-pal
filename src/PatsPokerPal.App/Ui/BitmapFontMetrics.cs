using System.Globalization;
using System.Text.RegularExpressions;

namespace PatsPokerPal.App.Ui;

/// <summary>One glyph's metrics from a .fnt "char" line, in baked px.</summary>
public readonly record struct GlyphMetrics(int Id, int Width, int Height, int XOffset, int YOffset, int XAdvance);

/// <summary>
/// An AngelCode BMFont text-format subfont (info size; common lineHeight/base; char and kerning lines), used to
/// measure text the way Yak2D's DrawString lays it out.
/// </summary>
public sealed class BitmapFontMetrics
{
    private readonly Dictionary<int, GlyphMetrics> _chars;
    private readonly Dictionary<(int First, int Second), int> _kernings;

    private BitmapFontMetrics(int size, int lineHeight, int baseLine, Dictionary<int, GlyphMetrics> chars,
        Dictionary<(int, int), int> kernings)
    {
        Size = size;
        LineHeight = lineHeight;
        Base = baseLine;
        _chars = chars;
        _kernings = kernings;
    }

    /// <summary>The baked size (info size).</summary>
    public int Size { get; }

    /// <summary>Ascent plus descent, in baked px.</summary>
    public int LineHeight { get; }

    /// <summary>Ascent, in baked px.</summary>
    public int Base { get; }

    public int CharCount => _chars.Count;

    public int KerningCount => _kernings.Count;

    public bool Has(int codePoint) => _chars.ContainsKey(codePoint);

    /// <summary>The glyph for a character; unknown characters measure as '?'.</summary>
    public GlyphMetrics Glyph(char c) =>
        _chars.TryGetValue(c, out var g) ? g : _chars.TryGetValue('?', out var q) ? q : default;

    public int Kerning(char first, char second)
    {
        int a = Has(first) ? first : '?';
        int b = Has(second) ? second : '?';
        return _kernings.TryGetValue((a, b), out int amount) ? amount : 0;
    }

    public static BitmapFontMetrics Load(string path) => Parse(File.ReadAllText(path));

    public static BitmapFontMetrics Parse(string text)
    {
        int size = 0, lineHeight = 0, baseLine = 0;
        var chars = new Dictionary<int, GlyphMetrics>();
        var kernings = new Dictionary<(int, int), int>();

        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            int space = line.IndexOf(' ');
            string tag = space < 0 ? line : line[..space];
            if (tag is not ("info" or "common" or "char" or "kerning"))
            {
                continue;
            }

            var kv = Pairs(space < 0 ? "" : line[(space + 1)..]);
            switch (tag)
            {
                case "info":
                    size = Math.Abs(Int(kv, "size"));
                    break;
                case "common":
                    lineHeight = Int(kv, "lineHeight");
                    baseLine = Int(kv, "base");
                    break;
                case "char":
                    int id = Int(kv, "id");
                    chars[id] = new GlyphMetrics(id, Int(kv, "width"), Int(kv, "height"), Int(kv, "xoffset"),
                        Int(kv, "yoffset"), Int(kv, "xadvance"));
                    break;
                case "kerning":
                    kernings[(Int(kv, "first"), Int(kv, "second"))] = Int(kv, "amount");
                    break;
            }
        }

        if (size == 0 || lineHeight == 0 || chars.Count == 0)
        {
            throw new FormatException("Not a BMFont text file: missing info size, common lineHeight or char lines.");
        }

        return new BitmapFontMetrics(size, lineHeight, baseLine, chars, kernings);
    }

    private static readonly Regex PairPattern = new("(\\w+)=(\"[^\"]*\"|\\S+)", RegexOptions.Compiled);

    private static Dictionary<string, string> Pairs(string rest)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match m in PairPattern.Matches(rest))
        {
            result[m.Groups[1].Value] = m.Groups[2].Value.Trim('"');
        }

        return result;
    }

    private static int Int(Dictionary<string, string> kv, string key) =>
        kv.TryGetValue(key, out string? v) ? int.Parse(v, NumberStyles.Integer, CultureInfo.InvariantCulture) : 0;
}

/// <summary>All baked sizes of one LoadFont family (files pp_&lt;family&gt;_&lt;size&gt;.fnt).</summary>
public sealed class FontFamily
{
    private readonly SortedDictionary<int, BitmapFontMetrics> _sizes;

    private FontFamily(string name, SortedDictionary<int, BitmapFontMetrics> sizes)
    {
        Name = name;
        _sizes = sizes;
    }

    public string Name { get; }

    public IReadOnlyCollection<int> BakedSizes => _sizes.Keys;

    public IEnumerable<BitmapFontMetrics> Subfonts => _sizes.Values;

    /// <summary>Loads every <paramref name="name"/>_&lt;size&gt;.fnt in <paramref name="directory"/> (e.g. name "pp_sans400").</summary>
    public static FontFamily Load(string directory, string name)
    {
        var pattern = new Regex("^" + Regex.Escape(name) + "_(\\d+)\\.fnt$");
        var sizes = new SortedDictionary<int, BitmapFontMetrics>();
        foreach (string path in Directory.EnumerateFiles(directory, name + "_*.fnt"))
        {
            var m = pattern.Match(Path.GetFileName(path));
            if (m.Success)
            {
                sizes[int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)] = BitmapFontMetrics.Load(path);
            }
        }

        if (sizes.Count == 0)
        {
            throw new FileNotFoundException($"No {name}_<size>.fnt files in {directory}.");
        }

        return new FontFamily(name, sizes);
    }

    /// <summary>The smallest baked size ≥ <paramref name="requested"/>, else the largest (Assets README "Picking a size").</summary>
    public int PickBaked(float requested) => TextLayout.PickBaked(_sizes.Keys, requested);

    public BitmapFontMetrics At(float requested) => _sizes[PickBaked(requested)];
}

/// <summary>The five families the app loads, for measuring.</summary>
public sealed class FontSet
{
    private readonly Dictionary<string, FontFamily> _families;

    public FontSet(IEnumerable<FontFamily> families)
    {
        _families = families.ToDictionary(f => f.Name, StringComparer.Ordinal);
    }

    public FontFamily this[string name] => _families[name];

    public static FontSet Load(string directory) =>
        new(FontNames.All.Select(n => FontFamily.Load(directory, n)));
}
