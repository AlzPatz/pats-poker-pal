using PatsPokerPal.App.Ui;
using Yak2D;

namespace PatsPokerPal.App.Tools;

/// <summary>One key event for the input rules: a key, or a typed character (exactly one is set).</summary>
public readonly record struct KeyEvent(InputKey? Key, char? Char);

/// <summary>
/// Yak2D key codes to input events (design notes, "Keys"): Space, Bksp (Ctrl+Bksp clears the board, Shift+Bksp
/// clears all), ← →, + and −
/// (main row and keypad), and the characters a card can be typed with: A K Q J T, the suits S H D C and the
/// digits (main row and keypad). Suit glyphs can't come from key codes; they are accepted by the controller and the
/// input script. Comparisons are plain <c>==</c> because some key codes are aliases of the same value
/// (e.g. KeypadSubtract / KeypadMinus).
/// </summary>
public static class KeyMap
{
    private static readonly KeyCode[] MainDigits =
    [
        KeyCode.Number0, KeyCode.Number1, KeyCode.Number2, KeyCode.Number3, KeyCode.Number4,
        KeyCode.Number5, KeyCode.Number6, KeyCode.Number7, KeyCode.Number8, KeyCode.Number9,
    ];

    private static readonly KeyCode[] KeypadDigits =
    [
        KeyCode.Keypad0, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4,
        KeyCode.Keypad5, KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, KeyCode.Keypad9,
    ];

    private static readonly (KeyCode Code, char Char)[] Letters =
    [
        (KeyCode.A, 'A'), (KeyCode.K, 'K'), (KeyCode.Q, 'Q'), (KeyCode.J, 'J'), (KeyCode.T, 'T'),
        (KeyCode.S, 'S'), (KeyCode.H, 'H'), (KeyCode.D, 'D'), (KeyCode.C, 'C'),
    ];

    /// <summary>The events for this update's pressed keys, in order; unmapped keys are skipped.</summary>
    public static IReadOnlyList<KeyEvent> Events(IEnumerable<KeyCode> pressed, bool shift, bool ctrl = false)
    {
        var events = new List<KeyEvent>();
        foreach (var code in pressed)
        {
            if (Map(code, shift, ctrl) is { } e)
            {
                events.Add(e);
            }
        }

        return events;
    }

    /// <summary>
    /// The window commands for this update's pressed keys, in order: F11 or Alt+Enter (main or keypad) toggles
    /// fullscreen, Esc leaves it; other keys give nothing.
    /// </summary>
    public static IReadOnlyList<WindowCommand> WindowCommands(IEnumerable<KeyCode> pressed, bool alt)
    {
        var commands = new List<WindowCommand>();
        foreach (var code in pressed)
        {
            if (code == KeyCode.F11)
            {
                commands.Add(WindowCommand.ToggleFullscreen);
            }
            else if (alt && (code == KeyCode.Enter || code == KeyCode.KeypadEnter))
            {
                commands.Add(WindowCommand.ToggleFullscreen);
            }
            else if (code == KeyCode.Escape)
            {
                commands.Add(WindowCommand.LeaveFullscreen);
            }
        }

        return commands;
    }

    /// <summary>
    /// One key code to its event, or null when the key does nothing. Bksp with Shift is Clear all (Shift wins, so
    /// Ctrl+Shift+Bksp is Shift+Bksp), with Ctrl Clear board, else Clear card.
    /// </summary>
    public static KeyEvent? Map(KeyCode code, bool shift, bool ctrl = false)
    {
        if (code == KeyCode.Space)
        {
            return new KeyEvent(InputKey.Space, null);
        }

        if (code == KeyCode.BackSpace)
        {
            var key = shift ? InputKey.ShiftBackspace : ctrl ? InputKey.CtrlBackspace : InputKey.Backspace;
            return new KeyEvent(key, null);
        }

        if (code == KeyCode.Left)
        {
            return new KeyEvent(InputKey.Left, null);
        }

        if (code == KeyCode.Right)
        {
            return new KeyEvent(InputKey.Right, null);
        }

        if (code == KeyCode.Plus || code == KeyCode.KeypadAdd || code == KeyCode.KeypadPlus)
        {
            return new KeyEvent(InputKey.Plus, null);
        }

        if (code == KeyCode.Minus || code == KeyCode.KeypadSubtract || code == KeyCode.KeypadMinus)
        {
            return new KeyEvent(InputKey.Minus, null);
        }

        for (int i = 0; i < 10; i++)
        {
            if (code == MainDigits[i] || code == KeypadDigits[i])
            {
                return new KeyEvent(null, (char)('0' + i));
            }
        }

        foreach (var (letter, ch) in Letters)
        {
            if (code == letter)
            {
                return new KeyEvent(null, ch);
            }
        }

        return null;
    }
}
