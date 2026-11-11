using PatsPokerPal.App.Tools;

namespace PatsPokerPal.App.Tests;

public class CaptureSettingsTests
{
    private static CaptureSettings From(params (string Key, string Value)[] env)
    {
        var map = env.ToDictionary(e => e.Key, e => e.Value);
        return CaptureSettings.FromEnvironment(k => map.TryGetValue(k, out var v) ? v : null);
    }

    [Fact]
    public void Keys_are_the_four_documented_names()
    {
        Assert.Equal("PPP_STATE", CaptureSettings.StateKey);
        Assert.Equal("PPP_SHOT_DIR", CaptureSettings.ShotDirKey);
        Assert.Equal("PPP_SHOT_EXIT", CaptureSettings.ShotExitKey);
        Assert.Equal("PPP_WINDOW", CaptureSettings.WindowKey);
    }

    [Fact]
    public void Nothing_set_is_normal_mode_showing_state_a()
    {
        var s = From();
        Assert.Null(s.State);
        Assert.Equal('a', s.ShownState);
        Assert.Null(s.ShotDir);
        Assert.False(s.ShotExit);
        Assert.Null(s.WindowWidth);
        Assert.False(s.IsCheckMode);
        Assert.False(s.WantsShot);
    }

    [Theory]
    [InlineData("a", 'a')]
    [InlineData("c", 'c')]
    [InlineData("f", 'f')]
    [InlineData(" e ", 'e')]
    [InlineData("g", 'g')]
    [InlineData("h", 'h')]
    public void State_accepts_letters_a_to_h(string value, char expected)
    {
        Assert.Equal(expected, From(("PPP_STATE", value)).State);
    }

    [Theory]
    [InlineData("i")]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("1")]
    [InlineData("A")]
    public void State_rejects_anything_else(string value)
    {
        var s = From(("PPP_STATE", value));
        Assert.Null(s.State);
        Assert.Equal('a', s.ShownState);
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("0", false)]
    [InlineData("true", false)]
    [InlineData("yes", false)]
    [InlineData(" 1", false)]
    [InlineData("11", false)]
    public void Shot_exit_needs_exactly_1(string value, bool expected)
    {
        Assert.Equal(expected, From(("PPP_SHOT_EXIT", value)).ShotExit);
    }

    [Theory]
    [InlineData("1152x720", 1152, 720)]
    [InlineData("1920X1080", 1920, 1080)]
    [InlineData(" 2560x1600 ", 2560, 1600)]
    public void Window_parses_WxH(string value, int w, int h)
    {
        var s = From(("PPP_WINDOW", value));
        Assert.Equal(w, s.WindowWidth);
        Assert.Equal(h, s.WindowHeight);
        Assert.True(s.IsCheckMode);
    }

    [Theory]
    [InlineData("1152")]
    [InlineData("x720")]
    [InlineData("0x720")]
    [InlineData("-1x5")]
    [InlineData("1152x720x3")]
    [InlineData("big")]
    [InlineData("1152*720")]
    public void Window_rejects_malformed_sizes(string value)
    {
        Assert.Null(CaptureSettings.ParseWindow(value));
        Assert.Null(From(("PPP_WINDOW", value)).WindowWidth);
    }

    [Fact]
    public void Shot_dir_turns_on_check_mode_and_names_the_png_by_state()
    {
        var s = From(("PPP_STATE", "e"), ("PPP_SHOT_DIR", "/tmp/shots"), ("PPP_SHOT_EXIT", "1"));
        Assert.True(s.IsCheckMode);
        Assert.True(s.WantsShot);
        Assert.True(s.ShotExit);
        Assert.Equal(Path.Combine("/tmp/shots", "state-e.png"), s.ShotPath(s.ShotDir!));
    }

    [Fact]
    public void State_alone_is_not_check_mode()
    {
        Assert.False(From(("PPP_STATE", "b")).IsCheckMode);
    }

    [Fact]
    public void The_input_script_is_the_fifth_key_and_turns_on_check_mode()
    {
        Assert.Equal("PPP_INPUT_SCRIPT", CaptureSettings.InputScriptKey);
        Assert.Equal("PPP_STATE|PPP_SHOT_DIR|PPP_SHOT_EXIT|PPP_WINDOW|PPP_INPUT_SCRIPT", string.Join("|", CaptureSettings.AllKeys));

        var s = From(("PPP_INPUT_SCRIPT", "30:click=61/558,60:key=As"));
        Assert.Equal("30:click=61/558,60:key=As", s.InputScript);
        Assert.True(s.IsCheckMode);
        Assert.Null(s.State);
        Assert.False(s.WantsShot);
    }

    [Fact]
    public void No_input_script_by_default_and_blank_is_none()
    {
        Assert.Null(From().InputScript);
        Assert.Null(From(("PPP_INPUT_SCRIPT", "  ")).InputScript);
    }
}
