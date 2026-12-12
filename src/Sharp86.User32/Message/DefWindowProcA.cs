using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Default processing of window messages.</summary>
[Dll("user32.dll")]
public static class DefWindowProcA
{
    public static uint Call(uint hwnd, uint msg, uint wp, uint lp) => DefWindowProcCore(hwnd, msg, wp, lp, false);
}
