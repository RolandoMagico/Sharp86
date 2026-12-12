using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Moves a window to the top of the z-order (and activates a top-level window).</summary>
[Dll("user32.dll")]
public static class BringWindowToTop
{
    public static bool Call(uint hwnd)
    {
        var w = Win(hwnd);
        if (w == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        if (!w.IsChildWindow) Activate(w);
        else { w.Parent!.Children.Remove(w); w.Parent.Children.Insert(0, w); }
        return true;
    }
}
