using Yak2D;

namespace PatsPokerPal.App.Ui;

/// <summary>A window key command: F11 / Alt+Enter toggles fullscreen, Esc leaves it.</summary>
public enum WindowCommand
{
    ToggleFullscreen,
    LeaveFullscreen,
}

/// <summary>
/// The display state a window command moves to. Fullscreen is always borderless; exclusive fullscreen is only
/// ever read (as a state to leave), never chosen.
/// </summary>
public static class FullscreenPolicy
{
    /// <summary>True for either fullscreen state, borderless or exclusive.</summary>
    public static bool IsFullscreen(DisplayState state) =>
        state == DisplayState.BorderlessFullScreen || state == DisplayState.FullScreen;

    /// <summary>The state to set for a command in the current state, or null for no change.</summary>
    public static DisplayState? Target(DisplayState current, WindowCommand cmd)
    {
        bool full = IsFullscreen(current);
        if (cmd == WindowCommand.ToggleFullscreen)
        {
            return full ? DisplayState.Normal : DisplayState.BorderlessFullScreen;
        }

        return full ? DisplayState.Normal : null;
    }
}
