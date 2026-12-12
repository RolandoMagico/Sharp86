using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the mouse cursor shape.</summary>
[Dll("user32.dll")]
public static class SetCursor
{
    public static uint Call(uint cursor)
    {
        uint old = Ui.Cursor;
        Ui.Cursor = cursor;
        return old;
    }
}
