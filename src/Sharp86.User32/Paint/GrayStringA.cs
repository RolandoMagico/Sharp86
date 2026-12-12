using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Draws grayed (disabled) text.</summary>
[Dll("user32.dll")]
public static class GrayStringA
{
    public static bool Call(uint hdc, uint brush, uint proc, uint data, int count, int x, int y, int cx, int cy)
    {
        var dc = G.GetDc(hdc);
        if (dc == null) return false;
        if (proc != 0) return E.CallGuest(proc, hdc, data, (uint)count) != 0;
        string s = count <= 0 ? A(data) : A(data)[..Math.Min(count, A(data).Length)];
        uint saved = dc.S.TextColor;
        dc.S.TextColor = SysColors[COLOR_GRAYTEXT];
        G.DrawExtTextOut(dc, x, y, 0, 0, s, 0);
        dc.S.TextColor = saved;
        return true;
    }
}
