using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the cursor state, shape and position.</summary>
[Dll("user32.dll")]
public static class GetCursorInfo
{
    public static bool Call(uint info)
    {
        // CURSORINFO: cbSize, flags, hCursor, ptScreenPos
        M.Write32(info + 4, Ui.CursorShow >= 0 ? 1u : 0u);
        M.Write32(info + 8, Ui.Cursor);
        M.Write32(info + 12, (uint)Ui.CursorX);
        M.Write32(info + 16, (uint)Ui.CursorY);
        return true;
    }
}
