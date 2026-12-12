using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Draws a dotted focus rectangle (XOR).</summary>
[Dll("user32.dll")]
public static class DrawFocusRect
{
    public static bool Call(uint hdc, uint rect)
    {
        var dc = G.GetDc(hdc);
        if (dc == null) return false;
        var r = G.ReadRect(rect);
        var a = dc.LpToDp(r.Left, r.Top);
        var b = dc.LpToDp(r.Right - 1, r.Bottom - 1);
        void Xor(int x, int y) { if ((x + y) % 2 == 0) dc.Surface.SetPixelBgra(x, y, dc.Surface.GetPixelBgra(x, y) ^ 0x00FFFFFFu); }
        for (int x = a.X; x <= b.X; x++) { Xor(x, a.Y); if (b.Y != a.Y) Xor(x, b.Y); }
        for (int y = a.Y + 1; y < b.Y; y++) { Xor(a.X, y); if (b.X != a.X) Xor(b.X, y); }
        return true;
    }
}
