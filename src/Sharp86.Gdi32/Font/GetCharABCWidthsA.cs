using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetCharABCWidthsA
{
    public static bool Call(uint hdc, uint first, uint last, uint pAbc)
    {
        var dc = GetDc(hdc);
        if (dc == null || pAbc == 0 || last < first) return false;
        uint b = (uint)Math.Max(1, dc.S.Font.CharWidth - 1);
        for (uint i = 0; i <= last - first; i++)
        {
            uint p = pAbc + i * 12;
            M.Write32(p + 0, 0);
            M.Write32(p + 4, b);
            M.Write32(p + 8, 1);
        }
        return true;
    }
}
