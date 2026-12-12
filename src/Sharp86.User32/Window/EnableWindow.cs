using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Enables or disables a window (WM_ENABLE). Returns whether it was disabled before.</summary>
[Dll("user32.dll")]
public static class EnableWindow
{
    public static bool Call(uint hwnd, bool enable)
    {
        var w = Win(hwnd);
        if (w == null) return false;
        bool wasDisabled = (w.Style & WS_DISABLED) != 0;
        if (wasDisabled == enable)
        {
            if (enable) w.Style &= ~WS_DISABLED; else w.Style |= WS_DISABLED;
            Send(w, WM_ENABLE, enable ? 1u : 0u, 0);
            Invalidate(w, null, true);
        }
        return wasDisabled;
    }
}
