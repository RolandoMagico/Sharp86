using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetTextExtentPointW
{
    public static bool Call(uint hdc, uint pStr, int c, uint psz) => GetTextExtentPoint32W.Call(hdc, pStr, c, psz);
}
