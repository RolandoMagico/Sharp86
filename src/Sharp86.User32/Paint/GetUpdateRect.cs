using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the bounding rectangle of the update region.</summary>
[Dll("user32.dll")]
public static class GetUpdateRect
{
    public static bool Call(uint hwnd, uint rect, bool erase)
    {
        var w = Win(hwnd);
        if (w == null) return false;
        if (rect != 0) G.WriteRect(rect, w.NeedsPaint ? w.Update : default);
        return w.NeedsPaint;
    }
}
