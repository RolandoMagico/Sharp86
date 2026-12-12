using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class EnumFontFamiliesW
{
    public static int Call(uint hdc, uint pFamily, uint lpProc, uint lParam) =>
        EnumFontFamiliesExA.EnumImpl(hdc, pFamily != 0 ? U(pFamily) : "", lpProc, lParam, wide: true);
}
