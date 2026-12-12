using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Draws text with tab stops (tabs are expanded to 8 spaces).</summary>
[Dll("user32.dll")]
public static class TabbedTextOutA
{
    public static uint Call(uint hdc, int x, int y, uint text, int count, int tabs, uint tabPositions, int origin)
    {
        var dc = G.GetDc(hdc);
        if (dc == null) return 0;
        string s = count < 0 ? ReadText(text, false) : false ? M.ReadUtf16(text, count) : A(text)[..Math.Min(count, A(text).Length)];
        s = s.Replace("\t", "        ");
        G.DrawExtTextOut(dc, x, y, 0, 0, s, 0);
        var (cx, cy) = G.MeasureText(dc, s);
        return (uint)(cx & 0xFFFF) | ((uint)cy << 16);
    }
}
