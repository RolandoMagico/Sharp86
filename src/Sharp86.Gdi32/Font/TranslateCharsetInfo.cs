using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class TranslateCharsetInfo
{
    public static bool Call(uint lpSrc, uint lpCs, uint dwFlags)
    {
        if (lpCs == 0) return false;
        M.Write32(lpCs + 0, 0);    // ANSI_CHARSET
        M.Write32(lpCs + 4, 1252); // ciACP
        M.Fill(lpCs + 8, 0, 24);
        M.Write32(lpCs + 24, 1);
        return true;
    }
}
