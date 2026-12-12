using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class EnumFontsA
{
    public static int Call(uint hdc, uint pFaceName, uint lpProc, uint lParam) =>
        EnumFontFamiliesExA.EnumImpl(hdc, pFaceName != 0 ? A(pFaceName) : "", lpProc, lParam, wide: false);
}
