using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Calls a window procedure (used when subclassing).</summary>
[Dll("user32.dll")]
public static class CallWindowProcA
{
    public static uint Call(uint proc, uint hwnd, uint msg, uint wp, uint lp) => CallProc(proc, Win(hwnd), hwnd, msg, wp, lp, false);
}
