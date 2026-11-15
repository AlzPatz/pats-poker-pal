using PatsPokerPal.App.Tools;
using PatsPokerPal.App.Ui;
using Yak2D;

namespace PatsPokerPal.App.Tests;

/// <summary>Yak2D key codes (a plain enum, no window needed) to the input rules' keys and typed characters.</summary>
public class KeyMapTests
{
    private static KeyEvent Map(KeyCode code, bool shift = false) =>
        KeyMap.Map(code, shift) ?? throw new InvalidOperationException($"{code} is not mapped");

    [Fact]
    public void Control_keys_map_to_input_keys()
    {
        Assert.Equal(new KeyEvent(InputKey.Space, null), Map(KeyCode.Space));
        Assert.Equal(new KeyEvent(InputKey.Backspace, null), Map(KeyCode.BackSpace));
        Assert.Equal(new KeyEvent(InputKey.ShiftBackspace, null), Map(KeyCode.BackSpace, shift: true));
        Assert.Equal(new KeyEvent(InputKey.Left, null), Map(KeyCode.Left));
        Assert.Equal(new KeyEvent(InputKey.Right, null), Map(KeyCode.Right));
    }

    [Fact]
    public void Ctrl_Bksp_clears_the_board_and_Ctrl_Shift_Bksp_counts_as_Shift_Bksp()
    {
        Assert.Equal(new KeyEvent(InputKey.CtrlBackspace, null), KeyMap.Map(KeyCode.BackSpace, shift: false, ctrl: true));
        Assert.Equal(new KeyEvent(InputKey.ShiftBackspace, null), KeyMap.Map(KeyCode.BackSpace, shift: true, ctrl: true));
        Assert.Equal(new KeyEvent(InputKey.Backspace, null), KeyMap.Map(KeyCode.BackSpace, shift: false, ctrl: false));
        Assert.Equal(new KeyEvent(InputKey.Space, null), KeyMap.Map(KeyCode.Space, shift: false, ctrl: true));
        Assert.Equal(new[] { new KeyEvent(InputKey.CtrlBackspace, null) }, KeyMap.Events([KeyCode.BackSpace], shift: false, ctrl: true));
        Assert.Null(KeyMap.Map(KeyCode.ControlLeft, false, true));
    }

    [Fact]
    public void Plus_and_minus_come_from_the_main_row_and_the_keypad()
    {
        foreach (var code in new[] { KeyCode.Plus, KeyCode.KeypadAdd, KeyCode.KeypadPlus })
        {
            Assert.Equal(new KeyEvent(InputKey.Plus, null), Map(code));
            Assert.Equal(new KeyEvent(InputKey.Plus, null), Map(code, shift: true));
        }

        foreach (var code in new[] { KeyCode.Minus, KeyCode.KeypadSubtract, KeyCode.KeypadMinus })
        {
            Assert.Equal(new KeyEvent(InputKey.Minus, null), Map(code));
        }
    }

    [Fact]
    public void Card_letters_are_typed_upper_case()
    {
        var pairs = new (KeyCode Code, char Char)[]
        {
            (KeyCode.A, 'A'), (KeyCode.K, 'K'), (KeyCode.Q, 'Q'), (KeyCode.J, 'J'), (KeyCode.T, 'T'),
            (KeyCode.S, 'S'), (KeyCode.H, 'H'), (KeyCode.D, 'D'), (KeyCode.C, 'C'),
        };
        foreach (var (code, ch) in pairs)
        {
            Assert.Equal(new KeyEvent(null, ch), Map(code));
            Assert.Equal(new KeyEvent(null, ch), Map(code, shift: true));
        }
    }

    [Fact]
    public void Digits_come_from_the_main_row_and_the_keypad()
    {
        var main = new[]
        {
            KeyCode.Number0, KeyCode.Number1, KeyCode.Number2, KeyCode.Number3, KeyCode.Number4,
            KeyCode.Number5, KeyCode.Number6, KeyCode.Number7, KeyCode.Number8, KeyCode.Number9,
        };
        var keypad = new[]
        {
            KeyCode.Keypad0, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4,
            KeyCode.Keypad5, KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, KeyCode.Keypad9,
        };
        for (int i = 0; i < 10; i++)
        {
            Assert.Equal(new KeyEvent(null, (char)('0' + i)), Map(main[i]));
            Assert.Equal(new KeyEvent(null, (char)('0' + i)), Map(keypad[i]));
        }
    }

    [Fact]
    public void Other_keys_do_nothing()
    {
        Assert.Null(KeyMap.Map(KeyCode.B, false));
        Assert.Null(KeyMap.Map(KeyCode.Z, false));
        Assert.Null(KeyMap.Map(KeyCode.ShiftLeft, false));
        Assert.Null(KeyMap.Map(KeyCode.Up, false));
    }

    [Fact]
    public void Events_keep_the_pressed_order_and_skip_unmapped_keys()
    {
        var events = KeyMap.Events(new[] { KeyCode.Number1, KeyCode.B, KeyCode.Number0, KeyCode.H, KeyCode.Space }, shift: false);
        Assert.Equal(4, events.Count);
        Assert.Equal(new KeyEvent(null, '1'), events[0]);
        Assert.Equal(new KeyEvent(null, '0'), events[1]);
        Assert.Equal(new KeyEvent(null, 'H'), events[2]);
        Assert.Equal(new KeyEvent(InputKey.Space, null), events[3]);
    }

    [Fact]
    public void F11_alt_enter_and_escape_are_window_commands()
    {
        var toggle = new[] { WindowCommand.ToggleFullscreen };
        Assert.Equal(toggle, KeyMap.WindowCommands([KeyCode.F11], alt: false));
        Assert.Equal(toggle, KeyMap.WindowCommands([KeyCode.Enter], alt: true));
        Assert.Equal(toggle, KeyMap.WindowCommands([KeyCode.KeypadEnter], alt: true));
        Assert.Empty(KeyMap.WindowCommands([KeyCode.Enter], alt: false));
        Assert.Equal(new[] { WindowCommand.LeaveFullscreen }, KeyMap.WindowCommands([KeyCode.Escape], alt: false));
        Assert.Empty(KeyMap.WindowCommands([KeyCode.A], alt: false));
    }

    [Fact]
    public void Window_keys_are_not_card_input()
    {
        Assert.Empty(KeyMap.Events([KeyCode.F11, KeyCode.Escape, KeyCode.Enter], false));
    }

    [Fact]
    public void Typed_key_events_drive_the_controller_end_to_end()
    {
        // "1", "0", "H" then Space through the same path the app uses: 10♥ placed, the Space is the separator.
        var vm = MockStates.Deal('a');
        foreach (var e in KeyMap.Events(new[] { KeyCode.Number1, KeyCode.Number0, KeyCode.H, KeyCode.Space }, shift: false))
        {
            vm = e.Key is InputKey key ? InputController.Key(vm, key, 0) : InputController.Type(vm, e.Char!.Value, 0);
        }

        Assert.Equal(new PatsPokerPal.Engine.Card(10, PatsPokerPal.Engine.Suit.Hearts), vm.Slots[ViewModel.You1]);
        Assert.Equal(RunState.Running, vm.RunState);
    }
}
