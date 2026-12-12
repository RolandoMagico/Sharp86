using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetCharWidth32A
{
    public static bool Call(uint hdc, uint first, uint last, uint pBuffer)
    {
        var dc = GetDc(hdc);
        if (dc == null || pBuffer == 0 || last < first) return false;
        uint w = (uint)dc.S.Font.CharWidth;
        for (uint i = 0; i <= last - first; i++) M.Write32(pBuffer + i * 4, w);
        return true;
    }
}
