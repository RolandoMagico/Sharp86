using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Subtracts a rectangle from another where the result is still a rectangle.</summary>
[Dll("user32.dll")]
public static class SubtractRect
{
    public static bool Call(uint dst, uint a, uint b)
    {
        var ra = G.ReadRect(a);
        var rb = G.ReadRect(b);
        var i = ra.Intersect(rb);
        if (!i.IsEmpty)
        {
            if (i.Top == ra.Top && i.Bottom == ra.Bottom) { if (i.Left == ra.Left) ra = ra with { Left = i.Right }; else if (i.Right == ra.Right) ra = ra with { Right = i.Left }; }
            else if (i.Left == ra.Left && i.Right == ra.Right) { if (i.Top == ra.Top) ra = ra with { Top = i.Bottom }; else if (i.Bottom == ra.Bottom) ra = ra with { Bottom = i.Top }; }
        }
        G.WriteRect(dst, ra.IsEmpty ? default : ra);
        return !ra.IsEmpty;
    }
}
