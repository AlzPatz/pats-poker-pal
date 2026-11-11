namespace PatsPokerPal.App.Ui;

/// <summary>Uniform scale and centring offsets for the window.</summary>
public readonly record struct WindowFit(float Scale, float OffsetX, float OffsetY)
{
    /// <summary>Virtual x (1280×800 space) to window pixels, y down.</summary>
    public float X(float vx) => vx * Scale + OffsetX;

    /// <summary>Virtual y (1280×800 space) to window pixels, y down.</summary>
    public float Y(float vy) => vy * Scale + OffsetY;

    /// <summary>
    /// Window pixels (origin top-left) back to the 1280×800 virtual space. False for points in the bands or
    /// outside the window's virtual frame, so pointer input there is ignored.
    /// </summary>
    public bool TryToVirtual(float px, float py, out float vx, out float vy)
    {
        if (Scale <= 0 || float.IsNaN(px) || float.IsNaN(py))
        {
            vx = vy = 0;
            return false;
        }

        vx = (px - OffsetX) / Scale;
        vy = (py - OffsetY) / Scale;
        return vx >= 0 && vx < WindowLayout.VirtualWidth && vy >= 0 && vy < WindowLayout.VirtualHeight;
    }
}

/// <summary>
/// The 1280×800 virtual space fitted to the window: s = min(w/1280, h/800), centred, with bg-coloured bands on
/// the extra axis and no reflow (design notes, "Grid and spacing").
/// </summary>
public static class WindowLayout
{
    public const int VirtualWidth = 1280;
    public const int VirtualHeight = 800;
    public const int MinWidth = 1152;
    public const int MinHeight = 720;

    /// <summary>Room left for the title bar and panels when picking the default size (playbook §5).</summary>
    public const int TitleBarAllowance = 64;

    /// <summary>Room left for the title bar when the minimum size shrinks to fit a small screen.</summary>
    public const int MinTitleBarAllowance = 80;

    /// <summary>
    /// The minimum window size on a display with these usable bounds: 1152×720, shrunk to the usable width and to
    /// the usable height less <see cref="MinTitleBarAllowance"/> on small screens, each at least 1.
    /// </summary>
    public static (int Width, int Height) MinSize(int usableWidth, int usableHeight) =>
        (Math.Max(1, Math.Min(MinWidth, usableWidth)), Math.Max(1, Math.Min(MinHeight, usableHeight - MinTitleBarAllowance)));

    public static WindowFit Fit(int width, int height)
    {
        float s = MathF.Min(width / (float)VirtualWidth, height / (float)VirtualHeight);
        return new WindowFit(s, (width - VirtualWidth * s) / 2f, (height - VirtualHeight * s) / 2f);
    }

    /// <summary>Share of the usable monitor area the default window fills on each axis.</summary>
    public const double ScreenFraction = 0.85;

    /// <summary>
    /// The largest 16:10 size that fits <see cref="ScreenFraction"/> of the usable width and of the usable height
    /// less the title bar allowance, rounded down, never below the minimum that fits the screen (<see cref="MinSize"/>). It depends only on the bounds
    /// (no DPI query), so a HiDPI panel reported in physical pixels opens big. Unknown or bad bounds give 1280×800.
    /// </summary>
    public static (int Width, int Height) DefaultSize(int usableWidth, int usableHeight)
    {
        int availableHeight = usableHeight - TitleBarAllowance;
        if (usableWidth <= 0 || availableHeight <= 0)
        {
            return (VirtualWidth, VirtualHeight);
        }

        double k = Math.Min(
            ScreenFraction * usableWidth / VirtualWidth,
            ScreenFraction * availableHeight / VirtualHeight);
        // Width comes from the rounded height so the shape stays 16:10 within a pixel.
        int h = (int)Math.Floor(VirtualHeight * k);
        int w = h * VirtualWidth / VirtualHeight;
        if (w < MinWidth || h < MinHeight)
        {
            return MinSize(usableWidth, usableHeight);
        }

        return (w, h);
    }
}
