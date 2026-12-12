using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns a DC for a window (the client area; frames are not drawn headless).</summary>
[Dll("user32.dll")]
public static class GetWindowDC
{
    public static uint Call(uint hwnd) => GetDC.Call(hwnd);
}
