using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Inverts the colours in a rectangle.</summary>
[Dll("user32.dll")]
public static class InvertRect
{
    public static bool Call(uint hdc, uint rect)
    {
        var dc = G.GetDc(hdc);
        if (dc == null) return false;
        var r = G.ReadRect(rect);
        var a = dc.LpToDp(r.Left, r.Top);
        var b = dc.LpToDp(r.Right, r.Bottom);
        for (int y = Math.Max(0, a.Y); y < Math.Min(dc.Surface.Height, b.Y); y++)
            for (int x = Math.Max(0, a.X); x < Math.Min(dc.Surface.Width, b.X); x++)
                dc.Surface.SetPixelBgra(x, y, dc.Surface.GetPixelBgra(x, y) ^ 0x00FFFFFFu);
        return true;
    }
}
