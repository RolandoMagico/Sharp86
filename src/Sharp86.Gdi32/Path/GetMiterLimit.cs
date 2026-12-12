using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetMiterLimit
{
    public static bool Call(uint hdc, uint pLimit)
    {
        var dc = GetDc(hdc);
        if (dc == null || pLimit == 0) return false;
        M.Write32(pLimit, BitConverter.SingleToUInt32Bits(dc.S.MiterLimit));
        return true;
    }
}
