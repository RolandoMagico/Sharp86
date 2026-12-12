using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Shows a context menu and waits for a choice (no input headless: nothing is chosen).</summary>
[Dll("user32.dll")]
public static class TrackPopupMenu
{
    public static int Call(uint menu, uint flags, int x, int y, int reserved, uint hwnd, uint rect) => 0;
}
