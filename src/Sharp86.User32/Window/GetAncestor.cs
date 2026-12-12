using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the parent, root or root owner of a window.</summary>
[Dll("user32.dll")]
public static class GetAncestor
{
    public static uint Call(uint hwnd, uint flags)
    {
        var w = Win(hwnd);
        if (w == null) return 0;
        switch (flags)
        {
            case 1: return w.IsChildWindow ? w.Parent!.Handle : DesktopHandle;   // GA_PARENT
            case 2: return TopLevelOf(w).Handle;                                  // GA_ROOT
            default:                                                              // GA_ROOTOWNER
                var t = TopLevelOf(w);
                while (Win(t.Owner) is { } o) t = TopLevelOf(o);
                return t.Handle;
        }
    }
}
