using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Copies a window's text without sending a message.</summary>
[Dll("user32.dll")]
public static class InternalGetWindowTextA
{
    public static int Call(uint hwnd, uint buf, int max) => Win(hwnd) is { } w && max > 0 ? WriteText(buf, w.Text, (uint)max, false) : 0;
}
