using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateFontIndirectA
{
    public static uint Call(uint pLogFont)
    {
        if (pLogFont == 0) return 0;
        var font = ReadLogFont(pLogFont, wide: false);
        if (font.Weight == 0) font.Weight = 400;
        if (string.IsNullOrEmpty(font.FaceName)) font.FaceName = "System";
        font.Handle = E.Handles.Add(font);
        return font.Handle;
    }
}
