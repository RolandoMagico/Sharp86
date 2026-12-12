using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Computes the bounding rectangle of two rectangles.</summary>
[Dll("user32.dll")]
public static class UnionRect
{
    public static bool Call(uint dst, uint a, uint b)
    {
        var ra = G.ReadRect(a);
        var rb = G.ReadRect(b);
        if (ra.IsEmpty) ra = rb; else if (!rb.IsEmpty) ra = new(Math.Min(ra.Left, rb.Left), Math.Min(ra.Top, rb.Top), Math.Max(ra.Right, rb.Right), Math.Max(ra.Bottom, rb.Bottom));
        G.WriteRect(dst, ra.IsEmpty ? default : ra);
        return !ra.IsEmpty;
    }
}
