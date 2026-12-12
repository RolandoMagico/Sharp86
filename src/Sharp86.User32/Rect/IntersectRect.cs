using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Computes the intersection of two rectangles.</summary>
[Dll("user32.dll")]
public static class IntersectRect
{
    public static bool Call(uint dst, uint a, uint b)
    {
        var r = G.ReadRect(a).Intersect(G.ReadRect(b));
        if (r.IsEmpty) { G.WriteRect(dst, default); return false; }
        G.WriteRect(dst, r);
        return true;
    }
}
