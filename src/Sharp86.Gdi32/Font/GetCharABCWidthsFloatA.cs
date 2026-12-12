using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetCharABCWidthsFloatA
{
    public static bool Call(uint hdc, uint first, uint last, uint pAbcf)
    {
        var dc = GetDc(hdc);
        if (dc == null || pAbcf == 0 || last < first) return false;
        uint bBits = BitConverter.SingleToUInt32Bits(Math.Max(1f, dc.S.Font.CharWidth - 1));
        uint cBits = BitConverter.SingleToUInt32Bits(1f);
        for (uint i = 0; i <= last - first; i++)
        {
            uint p = pAbcf + i * 12;
            M.Write32(p + 0, 0);
            M.Write32(p + 4, bBits);
            M.Write32(p + 8, cBits);
        }
        return true;
    }
}
