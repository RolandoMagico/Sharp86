using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the mouse position (host mouse input is processed first).</summary>
[Dll("user32.dll")]
public static class GetCursorPos
{
    public static bool Call(uint pt)
    {
        if (pt == 0) return false;
        PumpInput();
        M.Write32(pt, (uint)Ui.CursorX);
        M.Write32(pt + 4, (uint)Ui.CursorY);
        return true;
    }
}
