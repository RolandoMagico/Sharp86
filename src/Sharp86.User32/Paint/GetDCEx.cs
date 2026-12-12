using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns a DC for a window (clip region and flags are ignored).</summary>
[Dll("user32.dll")]
public static class GetDCEx
{
    public static uint Call(uint hwnd, uint clip, uint flags) => GetDC.Call(hwnd);
}
