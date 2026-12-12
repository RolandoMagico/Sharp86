using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class DPtoLP
{
    public static bool Call(uint hdc, uint pPts, int count)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || count < 0) return false;
        for (int i = 0; i < count; i++)
        {
            uint addr = pPts + (uint)i * 8;
            var p = ReadPoint(addr);
            var lp = dc.DpToLp(p.X, p.Y);
            WritePoint(addr, lp.X, lp.Y);
        }
        return true;
    }
}
