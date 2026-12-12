using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetMiterLimit
{
    public static bool Call(uint hdc, float limit, uint pOldLimit)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        if (pOldLimit != 0) M.Write32(pOldLimit, BitConverter.SingleToUInt32Bits(dc.S.MiterLimit));
        dc.S.MiterLimit = limit;
        return true;
    }
}
