using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetDeviceCaps
{
    public static int Call(uint hdc, int index)
    {
        var dc = GetDc(hdc);
        int bpp = dc?.IsMemory == true ? dc.Surface.BitsPerPixel : 32;
        int w = dc?.IsMemory == true ? dc.Surface.Width : ScreenWidth;
        int h = dc?.IsMemory == true ? dc.Surface.Height : ScreenHeight;
        return index switch
        {
            0 => 0x4000,            // DRIVERVERSION
            2 => 1,                 // TECHNOLOGY = DT_RASDISPLAY
            4 => w * 254 / 960,     // HORZSIZE (mm)
            6 => h * 254 / 960,     // VERTSIZE (mm)
            8 => w,                 // HORZRES
            10 => h,                // VERTRES
            12 => bpp,              // BITSPIXEL
            14 => 1,                // PLANES
            16 => -1,               // NUMBRUSHES
            18 => -1,               // NUMPENS
            20 => 0,                // NUMMARKERS
            22 => 0,                // NUMFONTS
            24 => bpp <= 8 ? (1 << bpp) : -1, // NUMCOLORS
            28 => 0x01FF,           // CURVECAPS
            30 => 0x00FE,           // LINECAPS
            32 => 0x00FF,           // POLYGONALCAPS
            34 => 0x7FFF,           // TEXTCAPS
            36 => 1,                // CLIPCAPS = CP_RECTANGLE
            38 => 0x7E99,           // RASTERCAPS (RC_BITBLT | RC_STRETCHBLT | RC_DIBTODEV | RC_DI_BITMAP | RC_STRETCHDIB | RC_FLOODFILL | ...)
            40 => 36,               // ASPECTX
            42 => 36,               // ASPECTY
            44 => 51,               // ASPECTXY
            88 => 96,               // LOGPIXELSX
            90 => 96,               // LOGPIXELSY
            104 => 256,             // SIZEPALETTE
            106 => 20,              // NUMRESERVED
            108 => 24,              // COLORRES
            110 => w,               // PHYSICALWIDTH
            111 => h,               // PHYSICALHEIGHT
            112 => 0,               // PHYSICALOFFSETX
            113 => 0,               // PHYSICALOFFSETY
            114 => 1,               // SCALINGFACTORX
            115 => 1,               // SCALINGFACTORY
            116 => 60,              // VREFRESH
            117 => ScreenHeight,    // DESKTOPVERTRES
            118 => ScreenWidth,     // DESKTOPHORZRES
            119 => 1,               // BLTALIGNMENT
            120 => 0x03,            // SHADEBLENDCAPS (SB_GRAD_RECT | SB_GRAD_TRI | SB_CONST_ALPHA)
            _ => 0,
        };
    }
}
