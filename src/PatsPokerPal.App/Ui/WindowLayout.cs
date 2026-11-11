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

    public static WindowFit Fit(int width, int height)
    {
        float s = MathF.Min(width / (float)VirtualWidth, height / (float)VirtualHeight);
        return new WindowFit(s, (width - VirtualWidth * s) / 2f, (height - VirtualHeight * s) / 2f);
    }

    /// <summary>
    /// 1280×800 when it fits the usable monitor area (less the title bar allowance), otherwise the largest whole
    /// size of the same shape that fits, never below the 1152×720 minimum. Unknown or bad bounds give 1280×800.
    /// </summary>
    public static (int Width, int Height) DefaultSize(int usableWidth, int usableHeight)
    {
        int availableHeight = usableHeight - TitleBarAllowance;
        if (usableWidth <= 0 || availableHeight <= 0)
        {
            return (VirtualWidth, VirtualHeight);
        }

        if (usableWidth >= VirtualWidth && availableHeight >= VirtualHeight)
        {
            return (VirtualWidth, VirtualHeight);
        }

        double k = Math.Min(usableWidth / (double)VirtualWidth, availableHeight / (double)VirtualHeight);
        int w = (int)Math.Floor(VirtualWidth * k);
        int h = (int)Math.Floor(VirtualHeight * k);
        return (Math.Max(w, MinWidth), Math.Max(h, MinHeight));
    }
}
