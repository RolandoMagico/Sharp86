using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateFontA
{
    public static uint Call(int cHeight, int cWidth, int cEscapement, int cOrientation, int cWeight,
                            uint bItalic, uint bUnderline, uint bStrikeOut, uint iCharSet,
                            uint iOutPrecision, uint iClipPrecision, uint iQuality, uint iPitchAndFamily, uint pszFaceName)
    {
        var font = new GdiFont
        {
            Height = cHeight, Width = cWidth, Escapement = cEscapement, Orientation = cOrientation,
            Weight = cWeight == 0 ? 400 : cWeight, Italic = (byte)bItalic, Underline = (byte)bUnderline,
            StrikeOut = (byte)bStrikeOut, CharSet = (byte)iCharSet, OutPrecision = (byte)iOutPrecision,
            ClipPrecision = (byte)iClipPrecision, Quality = (byte)iQuality, PitchAndFamily = (byte)iPitchAndFamily,
            FaceName = pszFaceName != 0 ? A(pszFaceName) : "System",
        };
        font.Handle = E.Handles.Add(font);
        return font.Handle;
    }
}
