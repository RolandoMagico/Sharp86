using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Increments or decrements the cursor display counter.</summary>
[Dll("user32.dll")]
public static class ShowCursor
{
    public static int Call(bool show)
    {
        int n = Ui.CursorShow += show ? 1 : -1;
        UpdateMouseMode();
        return n;
    }
}
