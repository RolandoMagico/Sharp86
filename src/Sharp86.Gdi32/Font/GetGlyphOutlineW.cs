using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetGlyphOutlineW
{
    public static uint Call(uint hdc, uint uChar, uint format, uint lpgm, uint cjBuffer, uint pvBuffer, uint lpmat2) =>
        GetGlyphOutlineA.Call(hdc, uChar, format, lpgm, cjBuffer, pvBuffer, lpmat2);
}
