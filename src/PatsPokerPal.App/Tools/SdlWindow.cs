using PatsPokerPal.App.Ui;
using Silk.NET.Maths;
using Silk.NET.SDL;

namespace PatsPokerPal.App.Tools;

/// <summary>
/// The only SDL use (Silk.NET.SDL): every monitor's usable bounds before the window exists, the centred-on-display
/// position value, the Windows per-monitor DPI hint, and the window's minimum size after it exists (Yak2D has no
/// API for these; playbook §5). Every call fails silently.
/// </summary>
public static unsafe class SdlWindow
{
    private const uint InitVideo = 0x00000020u; // SDL_INIT_VIDEO

    /// <summary>SDL_WINDOWPOS_CENTERED_MASK: a window position that centres the window on a display.</summary>
    public const int CentredOnDisplay = 0x2FFF0000;

    /// <summary>The window position value that centres the window on a display (SDL_WINDOWPOS_CENTERED_DISPLAY).</summary>
    public static int Centred(int displayIndex) => CentredOnDisplay | displayIndex;

    /// <summary>Usable bounds of every display, in display order; empty when SDL can't tell.</summary>
    public static IReadOnlyList<PixelRect> AllUsableBounds()
    {
        try
        {
            var sdl = Sdl.GetApi();
            if (sdl.InitSubSystem(InitVideo) != 0)
            {
                return Array.Empty<PixelRect>();
            }

            try
            {
                var list = new List<PixelRect>();
                int n = sdl.GetNumVideoDisplays();
                for (int i = 0; i < n; i++)
                {
                    Rectangle<int> rect = default;
                    if (sdl.GetDisplayUsableBounds(i, &rect) == 0 && rect.Size.X > 0 && rect.Size.Y > 0)
                    {
                        list.Add(new PixelRect(rect.Origin.X, rect.Origin.Y, rect.Size.X, rect.Size.Y));
                    }
                }

                return list;
            }
            finally
            {
                sdl.QuitSubSystem(InitVideo);
            }
        }
        catch
        {
            return Array.Empty<PixelRect>();
        }
    }

    /// <summary>Asks for per-monitor-v2 DPI awareness on Windows (ignored elsewhere); call before SDL video starts.</summary>
    public static void PreferPerMonitorDpi()
    {
        try
        {
            Sdl.GetApi().SetHint("SDL_WINDOWS_DPI_AWARENESS", "permonitorv2");
        }
        catch
        {
            // No SDL: the process keeps the system's default DPI handling.
        }
    }

    /// <summary>Sets the minimum size on the first SDL window among ids 1..8; false when none was found.</summary>
    public static bool TrySetMinimumSize(int width, int height)
    {
        try
        {
            var sdl = Sdl.GetApi();
            for (uint id = 1; id <= 8; id++)
            {
                Window* window = sdl.GetWindowFromID(id);
                if (window != null)
                {
                    sdl.SetWindowMinimumSize(window, width, height);
                    return true;
                }
            }
        }
        catch
        {
            // No SDL, or a different SDL instance: keep going without a minimum size.
        }

        return false;
    }
}
