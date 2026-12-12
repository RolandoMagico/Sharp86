using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Enables or disables scroll bar arrows.</summary>
[Dll("user32.dll")]
public static class EnableScrollBar
{
    public static bool Call(uint hwnd, uint bar, uint arrows) => true;
}
