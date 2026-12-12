using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the parent of a child window, or the owner of a popup window.</summary>
[Dll("user32.dll")]
public static class GetParent
{
    public static uint Call(uint hwnd)
    {
        var w = Win(hwnd);
        if (w == null) return Fail(ERROR_INVALID_WINDOW_HANDLE);
        if (w.IsChildWindow) return w.Parent!.Handle;
        return (w.Style & WS_POPUP) != 0 ? w.Owner : 0;
    }
}
