using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Shows or hides a window with an animation (shown/hidden immediately).</summary>
[Dll("user32.dll")]
public static class AnimateWindow
{
    public static bool Call(uint hwnd, uint time, uint flags) => Win(hwnd) is { } w && (ShowWindowCore(w, (flags & 0x10000) != 0 ? SW_HIDE : SW_SHOW) | true);
}
