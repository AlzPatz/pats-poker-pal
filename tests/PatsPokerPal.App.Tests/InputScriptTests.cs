using PatsPokerPal.App.Tools;
using PatsPokerPal.App.Ui;

namespace PatsPokerPal.App.Tests;

public class InputScriptTests
{
    [Fact]
    public void Parses_clicks_moves_keys_and_text_in_virtual_coordinates()
    {
        var script = InputScript.Parse("30:click=61/558,10:move=640.5/400,60:key=As,90:key=Space,91:key=10h,92:key=A♠");
        var steps = script.Steps;
        Assert.Equal(6, steps.Count);
        Assert.Equal(new ScriptStep(10, new ScriptMove(640.5f, 400)), steps[0]);
        Assert.Equal(new ScriptStep(30, new ScriptClick(61, 558)), steps[1]);
        Assert.Equal(new ScriptStep(60, new ScriptText("As")), steps[2]);
        Assert.Equal(new ScriptStep(90, new ScriptKey(InputKey.Space)), steps[3]);
        Assert.Equal(new ScriptStep(91, new ScriptText("10h")), steps[4]);
        Assert.Equal(new ScriptStep(92, new ScriptText("A♠")), steps[5]);
        Assert.Equal(92, script.LastTick);
    }

    [Theory]
    [InlineData("Space", InputKey.Space)]
    [InlineData("Bksp", InputKey.Backspace)]
    [InlineData("ShiftBksp", InputKey.ShiftBackspace)]
    [InlineData("CtrlBksp", InputKey.CtrlBackspace)]
    [InlineData("Left", InputKey.Left)]
    [InlineData("Right", InputKey.Right)]
    [InlineData("Plus", InputKey.Plus)]
    [InlineData("Minus", InputKey.Minus)]
    [InlineData("+", InputKey.Plus)]
    [InlineData("-", InputKey.Minus)]
    public void Key_names_are_keys(string value, InputKey key)
    {
        var step = Assert.Single(InputScript.Parse("5:key=" + value).Steps);
        Assert.Equal(new ScriptKey(key), step.Action);
    }

    [Fact]
    public void Any_other_key_value_is_typed_text_including_spaces()
    {
        var step = Assert.Single(InputScript.Parse("5:key=As Kd").Steps);
        Assert.Equal(new ScriptText("As Kd"), step.Action);
    }

    [Fact]
    public void Steps_sort_by_tick_and_keep_their_order_within_a_tick()
    {
        var script = InputScript.Parse("90:key=Plus,10:key=Ah,90:key=Minus, 40:click=1/2 ");
        var ticks = string.Join(",", script.Steps.Select(s => s.Tick));
        Assert.Equal("10,40,90,90", ticks);
        Assert.Equal(new ScriptKey(InputKey.Plus), script.Steps[2].Action);
        Assert.Equal(new ScriptKey(InputKey.Minus), script.Steps[3].Action);
        Assert.Equal(2, script.At(90).Count());
        Assert.Empty(script.At(11));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("click=1/2")]
    [InlineData("x:click=1/2")]
    [InlineData("-5:click=1/2")]
    [InlineData("5:click=1")]
    [InlineData("5:click=a/b")]
    [InlineData("5:click=1/2/3")]
    [InlineData("5:press=1/2")]
    [InlineData("5:key=")]
    [InlineData("5:click")]
    [InlineData("5")]
    public void Malformed_entries_are_ignored(string text)
    {
        Assert.Empty(InputScript.Parse(text).Steps);
        Assert.Equal(-1, InputScript.Parse(text).LastTick);
    }

    [Fact]
    public void Good_entries_survive_beside_bad_ones()
    {
        var script = InputScript.Parse("bad,20:click=10/20,,7:key=,30:move=nope,40:key=Qc");
        Assert.Equal("20,40", string.Join(",", script.Steps.Select(s => s.Tick)));
        Assert.Equal(40, script.LastTick);
    }

    [Fact]
    public void No_script_is_empty()
    {
        Assert.Empty(InputScript.Parse(null).Steps);
        Assert.Equal(-1, InputScript.Empty.LastTick);
    }
}
