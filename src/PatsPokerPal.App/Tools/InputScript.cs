using System.Globalization;
using PatsPokerPal.App.Ui;

namespace PatsPokerPal.App.Tools;

/// <summary>One scripted input action; coordinates are in the 1280×800 virtual space.</summary>
public abstract record ScriptAction;

/// <summary>The pointer moves to a virtual point (hover).</summary>
public sealed record ScriptMove(float X, float Y) : ScriptAction;

/// <summary>A left click at a virtual point (hover, then click).</summary>
public sealed record ScriptClick(float X, float Y) : ScriptAction;

/// <summary>A key press.</summary>
public sealed record ScriptKey(InputKey Key) : ScriptAction;

/// <summary>Typed text, e.g. "As", "10h" or "A♠".</summary>
public sealed record ScriptText(string Text) : ScriptAction;

/// <summary>An action applied on fixed update <see cref="Tick"/> (the first update is tick 1).</summary>
public sealed record ScriptStep(int Tick, ScriptAction Action);

/// <summary>
/// The scripted input replay for frame checks (the environment key is in <see cref="CaptureSettings"/>):
/// comma-separated entries <c>t:click=x/y</c>, <c>t:move=x/y</c> and <c>t:key=value</c>, where t is the fixed
/// update number and x/y are virtual px. Key values <c>Space|Bksp|CtrlBksp|ShiftBksp|Left|Right|Plus|Minus</c> (and
/// <c>+</c> / <c>-</c>) are keys; any other value is typed text. Malformed entries are ignored; steps are sorted by
/// tick, keeping the given order within a tick.
/// </summary>
public sealed class InputScript
{
    public static readonly InputScript Empty = new([]);

    private InputScript(IReadOnlyList<ScriptStep> steps)
    {
        Steps = steps;
    }

    public IReadOnlyList<ScriptStep> Steps { get; }

    /// <summary>The last scripted tick, or −1 with no steps.</summary>
    public int LastTick => Steps.Count == 0 ? -1 : Steps[Steps.Count - 1].Tick;

    /// <summary>The steps for one tick, in order.</summary>
    public IEnumerable<ScriptStep> At(int tick) => Steps.Where(s => s.Tick == tick);

    public static InputScript Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Empty;
        }

        var steps = new List<ScriptStep>();
        foreach (string raw in text.Split(','))
        {
            if (ParseEntry(raw.Trim()) is { } step)
            {
                steps.Add(step);
            }
        }

        return new InputScript(steps.OrderBy(s => s.Tick).ToList());
    }

    private static ScriptStep? ParseEntry(string entry)
    {
        int colon = entry.IndexOf(':');
        if (colon <= 0
            || !int.TryParse(entry[..colon], NumberStyles.None, CultureInfo.InvariantCulture, out int tick))
        {
            return null;
        }

        string rest = entry[(colon + 1)..];
        int eq = rest.IndexOf('=');
        if (eq <= 0)
        {
            return null;
        }

        string verb = rest[..eq].Trim();
        string value = rest[(eq + 1)..];
        ScriptAction? action = verb switch
        {
            "click" => Point(value) is { } c ? new ScriptClick(c.X, c.Y) : null,
            "move" => Point(value) is { } m ? new ScriptMove(m.X, m.Y) : null,
            "key" => KeyOrText(value),
            _ => null,
        };
        return action is null ? null : new ScriptStep(tick, action);
    }

    private static (float X, float Y)? Point(string value)
    {
        string[] parts = value.Split('/');
        if (parts.Length != 2
            || !float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
            || !float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
            || !float.IsFinite(x) || !float.IsFinite(y))
        {
            return null;
        }

        return (x, y);
    }

    private static ScriptAction? KeyOrText(string value)
    {
        if (value.Length == 0)
        {
            return null;
        }

        InputKey? key = value switch
        {
            "Space" => InputKey.Space,
            "Bksp" => InputKey.Backspace,
            "ShiftBksp" => InputKey.ShiftBackspace,
            "CtrlBksp" => InputKey.CtrlBackspace,
            "Left" => InputKey.Left,
            "Right" => InputKey.Right,
            "Plus" or "+" => InputKey.Plus,
            "Minus" or "-" => InputKey.Minus,
            _ => null,
        };
        return key is { } k ? new ScriptKey(k) : new ScriptText(value);
    }
}
