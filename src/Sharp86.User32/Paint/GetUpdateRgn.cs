using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns whether the window has an update region (SIMPLEREGION/NULLREGION).</summary>
[Dll("user32.dll")]
public static class GetUpdateRgn
{
    public static int Call(uint hwnd, uint rgn, bool erase) => Win(hwnd) is { } w ? (w.NeedsPaint ? 2 : 1) : 0;
}
