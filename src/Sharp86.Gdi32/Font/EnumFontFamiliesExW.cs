using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class EnumFontFamiliesExW
{
    public static int Call(uint hdc, uint lpLogfont, uint lpProc, uint lParam, uint dwFlags) =>
        EnumFontFamiliesExA.EnumImpl(hdc, lpLogfont != 0 ? U(lpLogfont + 28) : "", lpProc, lParam, wide: true);
}
