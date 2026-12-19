using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: the caret.</content>
public static partial class User32
{
    /// <summary>Creates the text cursor (not drawn headless).</summary>
    [Export]
    public static bool CreateCaret(uint hwnd, uint bitmap, int width, int height) => true;

    /// <summary>Destroys the text cursor.</summary>
    [Export]
    public static bool DestroyCaret() => true;

    /// <summary>Returns the caret blink time in milliseconds.</summary>
    [Export]
    public static uint GetCaretBlinkTime() => 530;

    /// <summary>Returns the position of the text cursor.</summary>
    [Export]
    public static bool GetCaretPos(uint pt)
    {
        M.Write32(pt, (uint)Ui.CaretX);
        M.Write32(pt + 4, (uint)Ui.CaretY);
        return true;
    }

    /// <summary>Hides the text cursor.</summary>
    [Export]
    public static bool HideCaret(uint hwnd) => true;

    /// <summary>Sets the caret blink time.</summary>
    [Export]
    public static bool SetCaretBlinkTime(uint ms) => true;

    /// <summary>Moves the text cursor.</summary>
    [Export]
    public static bool SetCaretPos(int x, int y)
    {
        Ui.CaretX = x;
        Ui.CaretY = y;
        return true;
    }

    /// <summary>Shows the text cursor.</summary>
    [Export]
    public static bool ShowCaret(uint hwnd) => true;
}
