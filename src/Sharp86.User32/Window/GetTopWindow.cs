using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the topmost child of a window (or the topmost top-level window).</summary>
[Dll("user32.dll")]
public static class GetTopWindow
{
    public static uint Call(uint hwnd) => ChildrenOf(hwnd).FirstOrDefault()?.Handle ?? 0;
}
