using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace PatsPokerPal.Engine;

/// <summary>
/// How <see cref="Range.Preset(string, PresetStyle)"/> builds a preset: <see cref="PresetStyle.Odds"/> takes the strongest
/// hands vs a random hand (preflop-order.tsv); <see cref="PresetStyle.Feel"/> takes the fixed lists of hands real players play.
/// </summary>
public enum PresetStyle
{
    Odds,
    Feel,
}

/// <summary>An immutable set of starting-hand classes, e.g. "77+ ATs+ KTs+ QJs AJo+ KQo".</summary>
public sealed class Range : IEquatable<Range>
{
    /// <summary>Feel "Any two": every class (1326 combos, 100%).</summary>
    public const string FeelAnyTwo = "any";

    /// <summary>Feel "Loose 40%" (518 combos, 39.06%).</summary>
    public const string FeelLoose =
        "22+ A2s+ K5s+ Q7s+ J7s+ T7s+ 97s+ 86s+ 75s+ 64s+ 54s A2o+ K9o+ Q9o+ J9o+ T9o 98o";

    /// <summary>Feel "Standard 25%" (326 combos, 24.59%).</summary>
    public const string FeelStandard = "22+ A2s+ K9s+ Q9s+ J9s+ T9s 98s 87s 76s 65s A8o+ KTo+ QTo+ JTo";

    /// <summary>Feel "Tight 10%" (128 combos, 9.65%).</summary>
    public const string FeelTight = "77+ ATs+ KTs+ QJs AJo+ KQo";

    private static readonly string[] Presets = ["Any two", "Loose 40%", "Standard 25%", "Tight 10%"];
    private static readonly double[] PresetTargets = [100, 40, 25, 10];
    private static readonly Lazy<Range>[] PresetCache = Enumerable.Range(0, Presets.Length)
        .Select(i => new Lazy<Range>(() => BuildPreset(PresetTargets[i])))
        .ToArray();

    private static readonly string[] FeelStrings = [FeelAnyTwo, FeelLoose, FeelStandard, FeelTight];
    private static readonly Lazy<Range>[] FeelCache = Enumerable.Range(0, Presets.Length)
        .Select(i => new Lazy<Range>(() => Parse(FeelStrings[i])))
        .ToArray();

    private readonly bool[] _members;
    private readonly HandClass[] _classes;

    private Range(bool[] members)
    {
        _members = members;
        var classes = new List<HandClass>();
        int combos = 0;
        for (int i = 0; i < members.Length; i++)
        {
            if (members[i])
            {
                var hand = HandClass.All[i];
                classes.Add(hand);
                combos += hand.Combos;
            }
        }

        _classes = classes.ToArray();
        Combos = combos;
    }

    public static Range Empty { get; } = new(new bool[169]);

    public static Range AnyTwo { get; } = new(Enumerable.Repeat(true, 169).ToArray());

    /// <summary>The preset names accepted by <see cref="Preset"/>, loosest first.</summary>
    public static IReadOnlyList<string> PresetNames => Presets;

    /// <summary>The member classes in <see cref="HandClass.All"/> order.</summary>
    public IReadOnlyCollection<HandClass> Classes => _classes;

    public int ClassCount => _classes.Length;

    /// <summary>Concrete two-card combos in the range (out of 1326).</summary>
    public int Combos { get; }

    /// <summary>Share of the 1326 combos, in percent.</summary>
    public double Percent => Combos * 100.0 / HandClass.TotalCombos;

    public bool IsAnyTwo => Combos == HandClass.TotalCombos;

    public bool IsEmpty => Combos == 0;

    public bool Contains(HandClass hand) => _members[hand.Index];

    public Range With(HandClass hand) => Set(hand, true);

    public Range Without(HandClass hand) => Set(hand, false);

    /// <summary>Adds the class if absent, removes it if present (grid editing).</summary>
    public Range Toggle(HandClass hand) => Set(hand, !Contains(hand));

    public static Range Of(IEnumerable<HandClass> hands)
    {
        ArgumentNullException.ThrowIfNull(hands);
        var members = new bool[169];
        foreach (var hand in hands)
        {
            members[hand.Index] = true;
        }

        return new Range(members);
    }

    /// <summary>Every concrete card pair of every member class.</summary>
    public IEnumerable<(Card, Card)> Combinations() => _classes.SelectMany(c => c.Combinations());

    /// <summary>
    /// Parses shorthand: tokens separated by spaces and/or commas, case-insensitive. Accepts <c>any</c>,
    /// pairs <c>XX</c>, <c>XX+</c>, <c>XX-YY</c>; non-pairs <c>HLs</c>, <c>HLo</c>, <c>HL</c> (both),
    /// <c>HLs+</c>/<c>HLo+</c>/<c>HL+</c> (low card up to one below the high card) and dash runs with the
    /// same high card and suffix such as <c>A5s-A2s</c>.
    /// </summary>
    public static Range Parse(string text)
    {
        if (!TryParse(text, out var range))
        {
            throw new FormatException($"'{text}' is not a hand range (expected e.g. \"77+ ATs+ KQo\").");
        }

        return range;
    }

    public static bool TryParse([NotNullWhen(true)] string? text, [NotNullWhen(true)] out Range? range)
    {
        range = null;
        if (text is null)
        {
            return false;
        }

        var members = new bool[169];
        var tokens = text.Split(new[] { ' ', ',', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string token in tokens)
        {
            if (!ParseToken(token, members))
            {
                return false;
            }
        }

        range = new Range(members);
        return true;
    }

    /// <summary>
    /// Canonical shorthand: "any" for every class, "" for none; otherwise pairs, then suited, then offsuit
    /// (each by high card descending), with runs of consecutive ranks written as <c>77+</c>/<c>ATs+</c> when
    /// they reach the top and <c>99-77</c>/<c>A5s-A2s</c> otherwise.
    /// </summary>
    public string Format()
    {
        if (IsAnyTwo)
        {
            return "any";
        }

        var tokens = new List<string>();

        // Pairs: the run's top is AA at most.
        AddRuns(tokens, Card.MaxRank, Card.MinRank, r => new HandClass(r, r, HandClassKind.Pair));

        foreach (var kind in new[] { HandClassKind.Suited, HandClassKind.Offsuit })
        {
            for (int high = Card.MaxRank; high > Card.MinRank; high--)
            {
                int h = high;
                AddRuns(tokens, high - 1, Card.MinRank, low => new HandClass(h, low, kind));
            }
        }

        return string.Join(' ', tokens);
    }

    public override string ToString() => Format();

    /// <summary>
    /// One of <see cref="PresetNames"/> (case-insensitive, trimmed). "Any two" is every class. The others walk
    /// the embedded preflop-order.tsv strongest first, keeping a running combo total c, with the target
    /// T = target% × 1326 / 100 (132.6, 331.5, 530.4 combos). The next hand is included while it brings the
    /// total strictly closer to the target (|c + combos − T| &lt; |c − T|); the walk stops at the first hand that
    /// does not. So the last hand is included exactly when that brings the total closer to the target.
    /// That is the <see cref="PresetStyle.Odds"/> style (the default). <see cref="PresetStyle.Feel"/> parses the
    /// fixed strings <see cref="FeelAnyTwo"/>, <see cref="FeelLoose"/>, <see cref="FeelStandard"/> and
    /// <see cref="FeelTight"/>. Each style returns the same instance per name on every call.
    /// </summary>
    /// <exception cref="ArgumentException">Unknown preset name.</exception>
    public static Range Preset(string name, PresetStyle style = PresetStyle.Odds)
    {
        ArgumentNullException.ThrowIfNull(name);
        string trimmed = name.Trim();
        for (int i = 0; i < Presets.Length; i++)
        {
            if (string.Equals(Presets[i], trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return style == PresetStyle.Feel ? FeelCache[i].Value : PresetCache[i].Value;
            }
        }

        throw new ArgumentException(
            $"Unknown range preset '{name}' (expected {string.Join(", ", Presets)}).", nameof(name));
    }

    public bool Equals(Range? other)
    {
        if (other is null)
        {
            return false;
        }

        for (int i = 0; i < _members.Length; i++)
        {
            if (_members[i] != other._members[i])
            {
                return false;
            }
        }

        return true;
    }

    public override bool Equals(object? obj) => Equals(obj as Range);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var hand in _classes)
        {
            hash.Add(hand.Index);
        }

        return hash.ToHashCode();
    }

    private Range Set(HandClass hand, bool member)
    {
        int index = hand.Index;
        if (_members[index] == member)
        {
            return this;
        }

        var members = (bool[])_members.Clone();
        members[index] = member;
        return new Range(members);
    }

    private static Range BuildPreset(double targetPercent)
    {
        if (targetPercent >= 100)
        {
            return AnyTwo;
        }

        double target = targetPercent * HandClass.TotalCombos / 100;
        var members = new bool[169];
        int total = 0;
        foreach (var (hand, combos, _) in PreflopOrder.Hands)
        {
            if (Math.Abs(total + combos - target) >= Math.Abs(total - target))
            {
                break;
            }

            members[hand.Index] = true;
            total += combos;
        }

        return new Range(members);
    }

    /// <summary>Writes maximal runs of member classes, ranks walked from <paramref name="top"/> down.</summary>
    private void AddRuns(List<string> tokens, int top, int bottom, Func<int, HandClass> classAt)
    {
        int r = top;
        while (r >= bottom)
        {
            if (!Contains(classAt(r)))
            {
                r--;
                continue;
            }

            int runTop = r;
            while (r - 1 >= bottom && Contains(classAt(r - 1)))
            {
                r--;
            }

            int runBottom = r;
            r--;

            if (runTop == runBottom)
            {
                tokens.Add(classAt(runTop).Name);
            }
            else if (runTop == top)
            {
                tokens.Add(classAt(runBottom).Name + "+");
            }
            else
            {
                tokens.Add(classAt(runTop).Name + "-" + classAt(runBottom).Name);
            }
        }
    }

    private static bool ParseToken(string token, bool[] members)
    {
        if (string.Equals(token, "any", StringComparison.OrdinalIgnoreCase))
        {
            Array.Fill(members, true);
            return true;
        }

        int dash = token.IndexOf('-');
        if (dash >= 0)
        {
            if (!TryPattern(token.Substring(0, dash), out var a) || !TryPattern(token.Substring(dash + 1), out var b))
            {
                return false;
            }

            if (a.IsPair != b.IsPair)
            {
                return false;
            }

            if (a.IsPair)
            {
                for (int r = Math.Min(a.High, b.High); r <= Math.Max(a.High, b.High); r++)
                {
                    members[new HandClass(r, r, HandClassKind.Pair).Index] = true;
                }

                return true;
            }

            if (a.High != b.High || a.Kinds != b.Kinds)
            {
                return false;
            }

            for (int low = Math.Min(a.Low, b.Low); low <= Math.Max(a.Low, b.Low); low++)
            {
                AddNonPair(members, a.High, low, a.Kinds);
            }

            return true;
        }

        bool plus = token.EndsWith('+');
        if (!TryPattern(plus ? token.Substring(0, token.Length - 1) : token, out var p))
        {
            return false;
        }

        if (p.IsPair)
        {
            for (int r = p.High; r <= (plus ? Card.MaxRank : p.High); r++)
            {
                members[new HandClass(r, r, HandClassKind.Pair).Index] = true;
            }

            return true;
        }

        for (int low = p.Low; low <= (plus ? p.High - 1 : p.Low); low++)
        {
            AddNonPair(members, p.High, low, p.Kinds);
        }

        return true;
    }

    private static void AddNonPair(bool[] members, int high, int low, Kinds kinds)
    {
        if ((kinds & Kinds.Suited) != 0)
        {
            members[new HandClass(high, low, HandClassKind.Suited).Index] = true;
        }

        if ((kinds & Kinds.Offsuit) != 0)
        {
            members[new HandClass(high, low, HandClassKind.Offsuit).Index] = true;
        }
    }

    /// <summary>"XX", "HL", "HLs" or "HLo" without any '+' or '-'.</summary>
    private static bool TryPattern(string text, out Pattern pattern)
    {
        pattern = default;
        if (text.Length is not (2 or 3))
        {
            return false;
        }

        int a = HandClass.ParseRank(text[0]);
        int b = HandClass.ParseRank(text[1]);
        if (a == 0 || b == 0)
        {
            return false;
        }

        if (a == b)
        {
            if (text.Length != 2)
            {
                return false;
            }

            pattern = new Pattern(a, a, Kinds.None);
            return true;
        }

        Kinds kinds = Kinds.Suited | Kinds.Offsuit;
        if (text.Length == 3)
        {
            switch (char.ToLowerInvariant(text[2]))
            {
                case 's':
                    kinds = Kinds.Suited;
                    break;
                case 'o':
                    kinds = Kinds.Offsuit;
                    break;
                default:
                    return false;
            }
        }

        pattern = new Pattern(Math.Max(a, b), Math.Min(a, b), kinds);
        return true;
    }

    [Flags]
    private enum Kinds
    {
        None = 0,
        Suited = 1,
        Offsuit = 2,
    }

    private readonly record struct Pattern(int High, int Low, Kinds Kinds)
    {
        public bool IsPair => High == Low;
    }
}

/// <summary>The embedded preflop-order.tsv: the 169 classes strongest first.</summary>
internal static class PreflopOrder
{
    public const string ResourceName = "PatsPokerPal.Engine.Data.preflop-order.tsv";

    private static readonly Lazy<Table> Data = new(Load);

    /// <summary>The 169 rows in file order (strongest first).</summary>
    public static IReadOnlyList<(HandClass Hand, int Combos, double CumulativePercent)> Hands => Data.Value.Rows;

    /// <summary>0 for the strongest class, 168 for the weakest.</summary>
    public static int Position(HandClass hand) => Data.Value.Positions[hand.Index];

    private static Table Load()
    {
        using var stream = typeof(Range).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidDataException($"The embedded resource {ResourceName} is missing.");
        using var reader = new StreamReader(stream, Encoding.UTF8);

        var rows = new List<(HandClass, int, double)>(169);
        var positions = new int[169];
        Array.Fill(positions, -1);
        int totalCombos = 0;
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            string[] cols = line.Split('\t');
            if (cols.Length < 6
                || !HandClass.TryParse(cols[1], out var hand)
                || !int.TryParse(cols[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int combos)
                || !double.TryParse(cols[5], NumberStyles.Float, CultureInfo.InvariantCulture, out double cumulative))
            {
                throw new InvalidDataException($"Bad row in {ResourceName}: '{line}'.");
            }

            if (combos != hand.Combos || positions[hand.Index] >= 0)
            {
                throw new InvalidDataException($"Bad or repeated hand in {ResourceName}: '{line}'.");
            }

            positions[hand.Index] = rows.Count;
            rows.Add((hand, combos, cumulative));
            totalCombos += combos;
        }

        if (rows.Count != 169 || totalCombos != HandClass.TotalCombos)
        {
            throw new InvalidDataException(
                $"{ResourceName} has {rows.Count} hands and {totalCombos} combos (expected 169 and 1326).");
        }

        return new Table(rows, positions);
    }

    private sealed record Table(IReadOnlyList<(HandClass Hand, int Combos, double CumulativePercent)> Rows, int[] Positions);
}
