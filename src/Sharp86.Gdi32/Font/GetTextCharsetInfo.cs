using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetTextCharsetInfo
{
    public static int Call(uint hdc, uint lpSig, uint dwFlags)
    {
        var dc = GetDc(hdc);
        if (dc == null) return 0;
        if (lpSig != 0)
        {
            M.Fill(lpSig, 0, 24);
            M.Write32(lpSig + 16, 1); // fsCsb[0]: Latin 1 (cp1252)
        }
        return dc.S.Font.CharSet;
    }
}
