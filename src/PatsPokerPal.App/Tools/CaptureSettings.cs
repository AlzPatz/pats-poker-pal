using System.Globalization;

namespace PatsPokerPal.App.Tools;

/// <summary>
/// Check-mode settings from the environment. This is the only file that names the PPP_* keys; the root README.md
/// documents them.
/// </summary>
public sealed record CaptureSettings
{
    /// <summary>Mock state to show: a, b, c, d, e, f, g or h.</summary>
    public const string StateKey = "PPP_STATE";

    /// <summary>Directory to save &lt;dir&gt;/state-&lt;x&gt;.png into, after the first full frame.</summary>
    public const string ShotDirKey = "PPP_SHOT_DIR";

    /// <summary>"1" exits after the shot is written (only that exact value).</summary>
    public const string ShotExitKey = "PPP_SHOT_EXIT";

    /// <summary>Forced window size "WxH", e.g. 1152x720.</summary>
    public const string WindowKey = "PPP_WINDOW";

    /// <summary>Scripted input for the live app, "t:click=x/y,t:move=x/y,t:key=As" (see <see cref="Tools.InputScript"/>).</summary>
    public const string InputScriptKey = "PPP_INPUT_SCRIPT";

    public static readonly string[] AllKeys = [StateKey, ShotDirKey, ShotExitKey, WindowKey, InputScriptKey];

    /// <summary>The state letter (a–h), or null for the default view (state a's deal).</summary>
    public char? State { get; init; }

    public string? ShotDir { get; init; }

    public bool ShotExit { get; init; }

    public int? WindowWidth { get; init; }

    public int? WindowHeight { get; init; }

    /// <summary>The raw input script, or null when unset or blank (only the live app, PPP_STATE unset, uses it).</summary>
    public string? InputScript { get; init; }

    /// <summary>
    /// Any PPP_SHOT_*, PPP_WINDOW or PPP_INPUT_SCRIPT key is set: the window size is fixed and SDL tweaks are skipped.
    /// </summary>
    public bool IsCheckMode { get; init; }

    /// <summary>The state the app shows ('a' when none is given).</summary>
    public char ShownState => State ?? 'a';

    public bool WantsShot => ShotDir is not null;

    public static CaptureSettings FromEnvironment() => FromEnvironment(Environment.GetEnvironmentVariable);

    public static CaptureSettings FromEnvironment(Func<string, string?> get)
    {
        string? state = get(StateKey);
        string? dir = get(ShotDirKey);
        string? exit = get(ShotExitKey);
        string? window = get(WindowKey);
        string? script = get(InputScriptKey);
        var size = ParseWindow(window);
        return new CaptureSettings
        {
            State = ParseState(state),
            ShotDir = string.IsNullOrWhiteSpace(dir) ? null : dir.Trim(),
            ShotExit = exit == "1",
            WindowWidth = size?.Width,
            WindowHeight = size?.Height,
            InputScript = string.IsNullOrWhiteSpace(script) ? null : script,
            IsCheckMode = !string.IsNullOrEmpty(dir) || !string.IsNullOrEmpty(exit) || !string.IsNullOrEmpty(window)
                || !string.IsNullOrEmpty(script),
        };
    }

    /// <summary>A single letter a–h (surrounding spaces ignored); anything else is null.</summary>
    public static char? ParseState(string? value)
    {
        string? v = value?.Trim();
        return v is { Length: 1 } && v[0] >= 'a' && v[0] <= 'h' ? v[0] : null;
    }

    /// <summary>"WxH" with positive whole numbers (x or X), e.g. "1920x1080"; anything else is null.</summary>
    public static (int Width, int Height)? ParseWindow(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string[] parts = value.Trim().Split('x', 'X');
        if (parts.Length != 2
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int w)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int h)
            || w <= 0 || h <= 0 || w > 16384 || h > 16384)
        {
            return null;
        }

        return (w, h);
    }

    /// <summary>&lt;dir&gt;/state-&lt;x&gt;.png.</summary>
    public string ShotPath(string dir) => Path.Combine(dir, $"state-{ShownState}.png");
}
