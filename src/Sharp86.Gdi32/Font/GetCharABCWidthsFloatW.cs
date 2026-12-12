using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetCharABCWidthsFloatW
{
    public static bool Call(uint hdc, uint first, uint last, uint pAbcf) => GetCharABCWidthsFloatA.Call(hdc, first, last, pAbcf);
}
