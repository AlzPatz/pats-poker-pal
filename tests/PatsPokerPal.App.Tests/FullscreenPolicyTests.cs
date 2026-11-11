using PatsPokerPal.App.Ui;
using Yak2D;

namespace PatsPokerPal.App.Tests;

/// <summary>Window commands to display states: borderless fullscreen only, never exclusive.</summary>
public class FullscreenPolicyTests
{
    [Fact]
    public void Toggle_enters_borderless_fullscreen_and_leaves_any_fullscreen()
    {
        Assert.Equal(DisplayState.BorderlessFullScreen, FullscreenPolicy.Target(DisplayState.Normal, WindowCommand.ToggleFullscreen));
        Assert.Equal(DisplayState.BorderlessFullScreen, FullscreenPolicy.Target(DisplayState.Maximised, WindowCommand.ToggleFullscreen));
        Assert.Equal(DisplayState.Normal, FullscreenPolicy.Target(DisplayState.BorderlessFullScreen, WindowCommand.ToggleFullscreen));
        Assert.Equal(DisplayState.Normal, FullscreenPolicy.Target(DisplayState.FullScreen, WindowCommand.ToggleFullscreen));
    }

    [Fact]
    public void Leave_only_acts_in_fullscreen()
    {
        Assert.Equal(DisplayState.Normal, FullscreenPolicy.Target(DisplayState.BorderlessFullScreen, WindowCommand.LeaveFullscreen));
        Assert.Null(FullscreenPolicy.Target(DisplayState.Normal, WindowCommand.LeaveFullscreen));
        Assert.Null(FullscreenPolicy.Target(DisplayState.Maximised, WindowCommand.LeaveFullscreen));
    }

    [Fact]
    public void No_state_and_command_picks_exclusive_fullscreen()
    {
        foreach (var state in Enum.GetValues<DisplayState>())
        {
            foreach (var cmd in Enum.GetValues<WindowCommand>())
            {
                Assert.NotEqual(DisplayState.FullScreen, FullscreenPolicy.Target(state, cmd));
            }
        }
    }
}
