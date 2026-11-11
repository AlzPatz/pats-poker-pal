using Silk.NET.Maths;
using Silk.NET.SDL;

namespace PatsPokerPal.App.Tools;

/// <summary>
/// The only SDL use (Silk.NET.SDL): the monitor's usable size before the window exists, and the window's minimum
/// size after it does (Yak2D has no API for either; playbook §5). Every call fails silently, and the app skips
/// both in check mode.
/// </summary>
public static unsafe class SdlWindow
{
    private const uint InitVideo = 0x00000020u; // SDL_INIT_VIDEO

    /// <summary>Usable bounds of display 0, or null when SDL can't tell.</summary>
    public static (int Width, int Height)? UsableBounds()
    {
        try
        {
            var sdl = Sdl.GetApi();
            if (sdl.InitSubSystem(InitVideo) != 0)
            {
                return null;
            }

            try
            {
                Rectangle<int> rect = default;
                if (sdl.GetDisplayUsableBounds(0, &rect) != 0)
                {
                    return null;
                }

                return rect.Size.X > 0 && rect.Size.Y > 0 ? (rect.Size.X, rect.Size.Y) : null;
            }
            finally
            {
                sdl.QuitSubSystem(InitVideo);
            }
        }
        catch
        {
            return null;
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
