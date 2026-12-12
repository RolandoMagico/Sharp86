using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Flashes a window's caption (no visible effect headless).</summary>
[Dll("user32.dll")]
public static class FlashWindow
{
    public static bool Call(uint hwnd, bool invert) => false;
}
