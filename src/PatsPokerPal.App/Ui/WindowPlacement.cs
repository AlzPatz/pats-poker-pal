using System.Text.Json;
using Yak2D;

namespace PatsPokerPal.App.Ui;

/// <summary>A rectangle in screen pixels (origin top-left).</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    /// <summary>True when both rectangles have area and overlap by a positive area.</summary>
    public bool Intersects(PixelRect o) =>
        Width > 0 && Height > 0 && o.Width > 0 && o.Height > 0
        && X < o.X + o.Width && o.X < X + Width
        && Y < o.Y + o.Height && o.Y < Y + Height;
}

/// <summary>
/// The saved normal-state window: X/Y are what the display reports as the window position (the client top-left),
/// Width/Height the client size, and whether it was maximised when the app closed.
/// </summary>
public sealed record WindowPlacement(int X, int Y, int Width, int Height, bool Maximised)
{
    public const string FileName = "window.json";

    /// <summary>Height of the strip under the title bar that has to be on some display to restore a position.</summary>
    public const int StripHeight = 40;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>window.json under the user's application-data folder, in a PatsPokerPal folder.</summary>
    public static string DefaultPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PatsPokerPal", FileName);

    /// <summary>
    /// Where and how big the window opens. No displays: 1280×800 centred on display 0. Nothing saved: the default
    /// size of display 0, centred. Saved and its title strip on some display: that display (the first it meets),
    /// the saved position, the saved size clamped between the display's minimum size and its usable bounds (less
    /// the title bar). Saved but off every display: centred on display 0, keeping the saved size (at least the
    /// minimum) if it fits there and using the default size if not. Maximise always follows the saved flag.
    /// </summary>
    public static OpenPlan Plan(WindowPlacement? saved, IReadOnlyList<PixelRect> usableBounds)
    {
        if (usableBounds.Count == 0)
        {
            return new OpenPlan(WindowLayout.VirtualWidth, WindowLayout.VirtualHeight, 0, null, false);
        }

        if (saved is null)
        {
            var u0 = usableBounds[0];
            var (dw, dh) = WindowLayout.DefaultSize(u0.Width, u0.Height);
            return new OpenPlan(dw, dh, 0, null, false);
        }

        var strip = new PixelRect(saved.X, saved.Y, saved.Width, StripHeight);
        for (int i = 0; i < usableBounds.Count; i++)
        {
            if (strip.Intersects(usableBounds[i]))
            {
                var u = usableBounds[i];
                var (minW, minH) = WindowLayout.MinSize(u.Width, u.Height);
                int w = Math.Clamp(saved.Width, minW, Math.Max(minW, u.Width));
                int h = Math.Clamp(saved.Height, minH, Math.Max(minH, u.Height - WindowLayout.MinTitleBarAllowance));
                return new OpenPlan(w, h, i, (saved.X, saved.Y), saved.Maximised);
            }
        }

        var first = usableBounds[0];
        var (fMinW, fMinH) = WindowLayout.MinSize(first.Width, first.Height);
        int fw = Math.Max(saved.Width, fMinW);
        int fh = Math.Max(saved.Height, fMinH);
        if (fw <= first.Width && fh <= first.Height)
        {
            return new OpenPlan(fw, fh, 0, null, saved.Maximised);
        }

        var (defW, defH) = WindowLayout.DefaultSize(first.Width, first.Height);
        return new OpenPlan(defW, defH, 0, null, saved.Maximised);
    }

    /// <summary>
    /// The position to put the window back at after a display-state change, or null for none. Leaving fullscreen
    /// (borderless or exclusive) into a normal window returns the last normal rect's position, because the platform
    /// restores it as the frame top while the display reports the client top, so the window would land a title bar
    /// lower each time. Every other change, or no rect known, returns null.
    /// </summary>
    public static (int X, int Y)? AfterStateChange(DisplayState previous, DisplayState current, PixelRect? normalRect)
    {
        bool leftFullscreen = FullscreenPolicy.IsFullscreen(previous);
        if (leftFullscreen && current == DisplayState.Normal && normalRect is { } r)
        {
            return (r.X, r.Y);
        }

        return null;
    }

    /// <summary>
    /// Frames to keep putting the window back at the normal rect after leaving fullscreen. The window manager can
    /// move or resize it again 1–14 frames after the state flips (live probe, 2026-11-14), so one reset loses.
    /// </summary>
    public const int SettleFrames = 60;

    /// <summary>During the settle after leaving fullscreen: whether the live window's position and size differ from the target.</summary>
    public static (bool SetPosition, bool SetSize) SettleStep(PixelRect live, PixelRect target) =>
        (live.X != target.X || live.Y != target.Y, live.Width != target.Width || live.Height != target.Height);

    /// <summary>The saved placement, or null when the file is missing, unreadable, not JSON or has no positive size. Never throws.</summary>
    public static WindowPlacement? Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            var dto = JsonSerializer.Deserialize<PlacementDto>(File.ReadAllText(path), Options);
            if (dto is null || dto.Width <= 0 || dto.Height <= 0)
            {
                return null;
            }

            return new WindowPlacement(dto.X, dto.Y, dto.Width, dto.Height, dto.Maximised);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Writes the placement as camelCase JSON, creating the folder. False on any failure; never throws.</summary>
    public static bool Save(string path, WindowPlacement p)
    {
        try
        {
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var dto = new PlacementDto { X = p.X, Y = p.Y, Width = p.Width, Height = p.Height, Maximised = p.Maximised };
            File.WriteAllText(path, JsonSerializer.Serialize(dto, Options));
            return true;
        }
        catch
        {
            return false;
        }
    }

    private sealed class PlacementDto
    {
        public int X { get; set; }

        public int Y { get; set; }

        public int Width { get; set; }

        public int Height { get; set; }

        public bool Maximised { get; set; }
    }
}

/// <summary>How the window opens: client size, the display it opens on, a position to restore (null = centred) and whether to maximise.</summary>
public sealed record OpenPlan(int Width, int Height, int DisplayIndex, (int X, int Y)? RestorePosition, bool Maximise);
