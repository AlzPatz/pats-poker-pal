using System.Text.Json;
using PatsPokerPal.Engine;

namespace PatsPokerPal.App.Ui;

/// <summary>An atlas cell in atlas px (top-left origin).</summary>
public readonly record struct AtlasRect(int X, int Y, int W, int H);

/// <summary>Assets/Cards/cards.json: key → [x, y, w, h] in the 2048×2048 card atlas.</summary>
public sealed class CardAtlas
{
    public const int AtlasSize = 2048;

    /// <summary>The suit glyph sizes baked as suit/&lt;s&gt;/&lt;px&gt; and suitmask/&lt;s&gt;/&lt;px&gt;.</summary>
    public static readonly int[] SuitSizes = [10, 16, 20, 34, 40];

    private readonly Dictionary<string, AtlasRect> _cells;

    private CardAtlas(Dictionary<string, AtlasRect> cells, int width, int height)
    {
        _cells = cells;
        Width = width;
        Height = height;
    }

    public int Width { get; }

    public int Height { get; }

    public IReadOnlyDictionary<string, AtlasRect> Cells => _cells;

    public static CardAtlas Load(string path) => Parse(File.ReadAllText(path));

    public static CardAtlas Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        int width = root.TryGetProperty("width", out var w) ? w.GetInt32() : AtlasSize;
        int height = root.TryGetProperty("height", out var h) ? h.GetInt32() : AtlasSize;
        var cells = new Dictionary<string, AtlasRect>(StringComparer.Ordinal);
        foreach (var cell in root.GetProperty("cells").EnumerateObject())
        {
            var a = cell.Value;
            cells[cell.Name] = new AtlasRect(a[0].GetInt32(), a[1].GetInt32(), a[2].GetInt32(), a[3].GetInt32());
        }

        return new CardAtlas(cells, width, height);
    }

    public bool TryGet(string key, out AtlasRect rect) => _cells.TryGetValue(key, out rect);

    public AtlasRect this[string key] => _cells[key];

    /// <summary>Normalised UVs (u0, v0, u1, v1) for a key: rect / atlas size.</summary>
    public (float U0, float V0, float U1, float V1) Uv(string key)
    {
        var r = _cells[key];
        return (r.X / (float)Width, r.Y / (float)Height, (r.X + r.W) / (float)Width, (r.Y + r.H) / (float)Height);
    }

    // ---- key builders ----
    public static string Slot(Card card) => "slot/" + card;

    public static string Deck(Card card) => "deck/" + card;

    public static string Mini(Card card) => "mini/" + card;

    public const string MiniUnknown = "mini/q";
    public const string Back = "back";
    public const string SlotEmpty = "slot_empty";
    public const string SlotEmptyHover = "slot_empty_hover";

    public static string SuitKey(Suit suit, int px) => $"suit/{SuitLetter(suit)}/{px}";

    public static string SuitMaskKey(Suit suit, int px) => $"suitmask/{SuitLetter(suit)}/{px}";

    public static char SuitLetter(Suit suit) => suit switch
    {
        Suit.Spades => 's',
        Suit.Hearts => 'h',
        Suit.Diamonds => 'd',
        _ => 'c',
    };
}
