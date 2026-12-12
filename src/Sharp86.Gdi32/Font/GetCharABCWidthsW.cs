using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetCharABCWidthsW
{
    public static bool Call(uint hdc, uint first, uint last, uint pAbc) => GetCharABCWidthsA.Call(hdc, first, last, pAbc);
}
