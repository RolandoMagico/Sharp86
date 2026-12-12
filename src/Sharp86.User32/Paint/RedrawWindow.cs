using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Invalidates, validates and/or repaints a window and its children.</summary>
[Dll("user32.dll")]
public static class RedrawWindow
{
    public static bool Call(uint hwnd, uint rect, uint rgn, uint flags)
    {
        const uint RDW_INVALIDATE = 0x1, RDW_ERASE = 0x4, RDW_VALIDATE = 0x8, RDW_ALLCHILDREN = 0x80, RDW_UPDATENOW = 0x100, RDW_ERASENOW = 0x200;
        var list = hwnd == 0 ? AllWindows().ToList() : Win(hwnd) is { } w ? ((flags & RDW_ALLCHILDREN) != 0 ? Tree(w).ToList() : [w]) : [];
        G.GdiRect? r = rect != 0 ? G.ReadRect(rect) : null;
        foreach (var x in list)
        {
            if ((flags & RDW_INVALIDATE) != 0) Invalidate(x, x.Handle == hwnd ? r : null, (flags & RDW_ERASE) != 0);
            if ((flags & RDW_VALIDATE) != 0) Validate(x, null);
        }
        if ((flags & (RDW_UPDATENOW | RDW_ERASENOW)) != 0)
            foreach (var x in list) if (x.NeedsPaint && ReallyVisible(x)) Send(x, WM_PAINT, 0, 0);
        return true;
    }
}
