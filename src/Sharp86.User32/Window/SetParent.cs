using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Moves a window to another parent (or makes it top-level).</summary>
[Dll("user32.dll")]
public static class SetParent
{
    public static uint Call(uint hwnd, uint newParent)
    {
        var w = Win(hwnd);
        if (w == null) return Fail(ERROR_INVALID_WINDOW_HANDLE);
        var np = newParent == 0 || newParent == DesktopHandle ? null : Win(newParent);
        if (newParent != 0 && newParent != DesktopHandle && np == null) return Fail(ERROR_INVALID_WINDOW_HANDLE);
        uint old = w.IsChildWindow ? w.Parent!.Handle : DesktopHandle;
        if (w.IsChildWindow) w.Parent!.Children.Remove(w); else Ui.TopLevel.Remove(w);
        w.Parent = np;
        // as on Windows, the window goes to the top of the new parent's z-order
        if (np != null) { np.Children.Insert(0, w); w.Style |= WS_CHILD; }
        else { Ui.TopLevel.Insert(0, w); w.Style &= ~WS_CHILD; }
        Invalidate(w, null, true);
        return old;
    }
}
