using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Moves the mouse cursor.</summary>
[Dll("user32.dll")]
public static class SetCursorPos
{
    public static bool Call(int x, int y)
    {
        PumpInput(); // movements that happened before belong to the old position
        Ui.CursorX = Math.Clamp(x, 0, ScreenWidth - 1);
        Ui.CursorY = Math.Clamp(y, 0, ScreenHeight - 1);
        if (Ui.CursorShow < 0 && !Ui.CursorWarped) { Ui.CursorWarped = true; UpdateMouseMode(); }
        return true;
    }
}
