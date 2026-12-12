using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Calls a window procedure directly and returns its result.</summary>
[Dll("user32.dll")]
public static class SendMessageA
{
    public static uint Call(uint hwnd, uint msg, uint wp, uint lp) => SendTo(hwnd, msg, wp, lp, false);
}
