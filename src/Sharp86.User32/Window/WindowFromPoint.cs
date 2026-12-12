using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>
/// Returns the window at a screen position, with Windows' hit testing: group boxes and plain static controls
/// (HTTRANSPARENT) let the point through to the controls below them.
/// </summary>
[Dll("user32.dll")]
public static class WindowFromPoint
{
    public static uint Call(int x, int y) => HitTest(x, y, capture: false)?.Handle ?? 0;
}
