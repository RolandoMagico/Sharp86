using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetCharWidthA
{
    public static bool Call(uint hdc, uint first, uint last, uint pBuffer) => GetCharWidth32A.Call(hdc, first, last, pBuffer);
}
