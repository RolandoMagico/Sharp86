using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns details of a scroll bar (not available headless).</summary>
[Dll("user32.dll")]
public static class GetScrollBarInfo
{
    public static bool Call(uint hwnd, int obj, uint info) => false;
}
