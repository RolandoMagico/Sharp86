using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll (DCs, bitmaps/DIBs, Blt/ROP3, shapes, regions, fonts, paths): constants, colours, geometry and the global GDI state.</summary>
[Dll("gdi32.dll")]
public static partial class Gdi32
{
    public const uint CLR_INVALID = 0xFFFFFFFF;
    public const uint HGDI_ERROR = 0xFFFFFFFF;
    public const uint ScreenDcHandle = 0x20000;
    public const int ScreenWidth = 1920;
    public const int ScreenHeight = 1080;

    // Stock objects (0..19)
    public const int WHITE_BRUSH = 0, LTGRAY_BRUSH = 1, GRAY_BRUSH = 2, DKGRAY_BRUSH = 3, BLACK_BRUSH = 4,
        NULL_BRUSH = 5, HOLLOW_BRUSH = 5, WHITE_PEN = 6, BLACK_PEN = 7, NULL_PEN = 8,
        OEM_FIXED_FONT = 10, ANSI_FIXED_FONT = 11, ANSI_VAR_FONT = 12, SYSTEM_FONT = 13,
        DEVICE_DEFAULT_FONT = 14, DEFAULT_PALETTE = 15, SYSTEM_FIXED_FONT = 16, DEFAULT_GUI_FONT = 17,
        DC_BRUSH = 18, DC_PEN = 19;

    // Object types (GetObjectType)
    public const uint OBJ_PEN = 1, OBJ_BRUSH = 2, OBJ_DC = 3, OBJ_METADC = 4, OBJ_PAL = 5, OBJ_FONT = 6,
        OBJ_BITMAP = 7, OBJ_REGION = 8, OBJ_METAFILE = 9, OBJ_MEMDC = 10, OBJ_EXTPEN = 11,
        OBJ_ENHMETADC = 12, OBJ_ENHMETAFILE = 13, OBJ_COLORSPACE = 14;

    // Pen styles
    public const uint PS_SOLID = 0, PS_DASH = 1, PS_DOT = 2, PS_DASHDOT = 3, PS_DASHDOTDOT = 4,
        PS_NULL = 5, PS_INSIDEFRAME = 6, PS_USERSTYLE = 7, PS_ALTERNATE = 8, PS_STYLE_MASK = 0xF;

    // Brush styles
    public const uint BS_SOLID = 0, BS_NULL = 1, BS_HOLLOW = 1, BS_HATCHED = 2, BS_PATTERN = 3,
        BS_INDEXED = 4, BS_DIBPATTERN = 5, BS_DIBPATTERNPT = 6, BS_PATTERN8X8 = 7, BS_DIBPATTERN8X8 = 8;

    // Background / PolyFill / Map / Graphics modes
    public const int TRANSPARENT = 1, OPAQUE = 2;
    public const int ALTERNATE = 1, WINDING = 2;
    public const int MM_TEXT = 1, MM_LOMETRIC = 2, MM_HIMETRIC = 3, MM_LOENGLISH = 4,
        MM_HIENGLISH = 5, MM_TWIPS = 6, MM_ISOTROPIC = 7, MM_ANISOTROPIC = 8;
    public const int GM_COMPATIBLE = 1, GM_ADVANCED = 2;
    public const int MWT_IDENTITY = 1, MWT_LEFTMULTIPLY = 2, MWT_RIGHTMULTIPLY = 3;
    public const int AD_COUNTERCLOCKWISE = 1, AD_CLOCKWISE = 2;
    public const int BLACKONWHITE = 1, WHITEONBLACK = 2, COLORONCOLOR = 3, HALFTONE = 4;

    // Regions
    public const int RGN_ERROR = 0, NULLREGION = 1, SIMPLEREGION = 2, COMPLEXREGION = 3;
    public const int RGN_AND = 1, RGN_OR = 2, RGN_XOR = 3, RGN_DIFF = 4, RGN_COPY = 5;

    // DIB
    public const uint DIB_RGB_COLORS = 0, DIB_PAL_COLORS = 1;
    public const uint BI_RGB = 0, BI_RLE8 = 1, BI_RLE4 = 2, BI_BITFIELDS = 3;

    // Text alignment & ExtTextOut
    public const uint TA_NOUPDATECP = 0, TA_UPDATECP = 1, TA_LEFT = 0, TA_RIGHT = 2, TA_CENTER = 6,
        TA_TOP = 0, TA_BOTTOM = 8, TA_BASELINE = 24;
    public const uint ETO_OPAQUE = 2, ETO_CLIPPED = 4;

    // Path point types
    public const byte PT_CLOSEFIGURE = 0x01, PT_LINETO = 0x02, PT_BEZIERTO = 0x04, PT_MOVETO = 0x06;

    // Raster ops (ROP2)
    public const int R2_BLACK = 1, R2_NOTMERGEPEN = 2, R2_MASKNOTPEN = 3, R2_NOTCOPYPEN = 4,
        R2_MASKPENNOT = 5, R2_NOT = 6, R2_XORPEN = 7, R2_NOTMASKPEN = 8, R2_MASKPEN = 9,
        R2_NOTXORPEN = 10, R2_NOP = 11, R2_MERGENOTPEN = 12, R2_COPYPEN = 13,
        R2_MERGEPENNOT = 14, R2_MERGEPEN = 15, R2_WHITE = 16;

    // Raster ops (ROP3)
    public const uint SRCCOPY = 0x00CC0020, SRCPAINT = 0x00EE0086, SRCAND = 0x008800C6,
        SRCINVERT = 0x00660046, SRCERASE = 0x00440328, NOTSRCCOPY = 0x00330008,
        NOTSRCERASE = 0x001100A6, MERGECOPY = 0x00C000CA, MERGEPAINT = 0x00BB0226,
        PATCOPY = 0x00F00021, PATPAINT = 0x00FB0A09, PATINVERT = 0x005A0049,
        DSTINVERT = 0x00550009, BLACKNESS = 0x00000042, WHITENESS = 0x00FF0062;

    public static void Trace(string message)
    {
        if (E.Options.Trace)
        {
            E.Log("[gdi32] " + message);
        }
    }

    // ------------------------------------------------------------------ Color helpers

    /// <summary>Converts Win32 COLORREF (0x00BBGGRR) to internal BGRA uint32 (0xFFRRGGBB).</summary>
    public static uint ColorRefToBgra(uint colorRef)
    {
        uint r = colorRef & 0xFF;
        uint g = (colorRef >> 8) & 0xFF;
        uint b = (colorRef >> 16) & 0xFF;
        return 0xFF000000u | (r << 16) | (g << 8) | b;
    }

    /// <summary>Converts internal BGRA uint32 (0xAARRGGBB) to Win32 COLORREF (0x00BBGGRR).</summary>
    public static uint BgraToColorRef(uint bgra)
    {
        uint r = (bgra >> 16) & 0xFF;
        uint g = (bgra >> 8) & 0xFF;
        uint b = bgra & 0xFF;
        return (b << 16) | (g << 8) | r;
    }

    // ------------------------------------------------------------------ Geometry structs

    public readonly record struct GdiPoint(int X, int Y);
    public readonly record struct GdiRect(int Left, int Top, int Right, int Bottom)
    {
        public int Width => Right - Left;
        public int Height => Bottom - Top;
        public bool IsEmpty => Right <= Left || Bottom <= Top;
        public bool Contains(int x, int y) => x >= Left && x < Right && y >= Top && y < Bottom;
        public GdiRect Normalized() => new(Math.Min(Left, Right), Math.Min(Top, Bottom), Math.Max(Left, Right), Math.Max(Top, Bottom));
        public GdiRect Offset(int dx, int dy) => new(Left + dx, Top + dy, Right + dx, Bottom + dy);
        public GdiRect Intersect(GdiRect o) => new(Math.Max(Left, o.Left), Math.Max(Top, o.Top), Math.Min(Right, o.Right), Math.Min(Bottom, o.Bottom));
    }

    public static GdiRect ReadRect(uint p) => new((int)M.Read32(p), (int)M.Read32(p + 4), (int)M.Read32(p + 8), (int)M.Read32(p + 12));
    public static void WriteRect(uint p, GdiRect r)
    {
        M.Write32(p, (uint)r.Left);
        M.Write32(p + 4, (uint)r.Top);
        M.Write32(p + 8, (uint)r.Right);
        M.Write32(p + 12, (uint)r.Bottom);
    }
    public static GdiPoint ReadPoint(uint p) => new((int)M.Read32(p), (int)M.Read32(p + 4));
    public static void WritePoint(uint p, int x, int y)
    {
        M.Write32(p, (uint)x);
        M.Write32(p + 4, (uint)y);
    }
    public static void WriteSize(uint p, int cx, int cy)
    {
        M.Write32(p, (uint)cx);
        M.Write32(p + 4, (uint)cy);
    }

    // ------------------------------------------------------------------ Per-emulator GDI state

    public sealed class GdiState
    {
        public readonly uint[] Stock = new uint[20];
        public readonly GdiDc ScreenDc;
        public readonly GdiBitmap DefaultMonoBitmap;
        public uint BatchLimit = 20;
        public byte[] SystemGammaRamp = CreateDefaultGammaRamp();

        public GdiState()
        {
            uint Reg(GdiObject o)
            {
                o.IsStock = true;
                o.Handle = E.Handles.Add(o);
                return o.Handle;
            }

            Stock[WHITE_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0xFFFFFF });
            Stock[LTGRAY_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0xC0C0C0 });
            Stock[GRAY_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0x808080 });
            Stock[DKGRAY_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0x404040 });
            Stock[BLACK_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0x000000 });
            Stock[NULL_BRUSH] = Reg(new GdiBrush { Style = BS_NULL });

            Stock[WHITE_PEN] = Reg(new GdiPen { Style = PS_SOLID, Width = 1, Color = 0xFFFFFF });
            Stock[BLACK_PEN] = Reg(new GdiPen { Style = PS_SOLID, Width = 1, Color = 0x000000 });
            Stock[NULL_PEN] = Reg(new GdiPen { Style = PS_NULL });

            Stock[OEM_FIXED_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "Terminal", PitchAndFamily = 0x31 });
            Stock[ANSI_FIXED_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "Courier", PitchAndFamily = 0x31 });
            Stock[ANSI_VAR_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "MS Sans Serif", PitchAndFamily = 0x22 });
            Stock[SYSTEM_FONT] = Reg(new GdiFont { Height = 16, Width = 8, Weight = 700, FaceName = "System", PitchAndFamily = 0x22 });
            Stock[DEVICE_DEFAULT_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "System", PitchAndFamily = 0x22 });
            Stock[SYSTEM_FIXED_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "Fixedsys", PitchAndFamily = 0x31 });
            Stock[DEFAULT_GUI_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "MS Shell Dlg", PitchAndFamily = 0x22 });

            Stock[DEFAULT_PALETTE] = Reg(new GdiPalette { Entries = CreateDefault20Palette() });
            Stock[DC_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0xFFFFFF });
            Stock[DC_PEN] = Reg(new GdiPen { Style = PS_SOLID, Width = 1, Color = 0x000000 });

            DefaultMonoBitmap = new GdiBitmap { Width = 1, Height = 1, Planes = 1, BitsPerPixel = 1, IsStock = true };
            DefaultMonoBitmap.Handle = E.Handles.Add(DefaultMonoBitmap);

            var screenBmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32, IsStock = true };
            ScreenDc = new GdiDc { Handle = ScreenDcHandle, IsScreen = true, IsStock = true };
            InitDcDefaults(ScreenDc, screenBmp);
        }

        public void InitDcDefaults(GdiDc dc, GdiBitmap bmp)
        {
            dc.S.Pen = (GdiPen)E.Handles.Get(Stock[BLACK_PEN])!;
            dc.S.Brush = (GdiBrush)E.Handles.Get(Stock[WHITE_BRUSH])!;
            dc.S.Font = (GdiFont)E.Handles.Get(Stock[SYSTEM_FONT])!;
            dc.S.Palette = (GdiPalette)E.Handles.Get(Stock[DEFAULT_PALETTE])!;
            dc.S.Bitmap = bmp;
        }

        static uint[] CreateDefault20Palette() =>
        [
            0x000000, 0x000080, 0x008000, 0x008080, 0x800000, 0x800080, 0x808000, 0xC0C0C0,
            0xC0DCC0, 0xF0CAA6, 0xF0FBFF, 0xA4A0A0, 0x808080, 0x0000FF, 0x00FF00, 0x00FFFF,
            0xFF0000, 0xFF00FF, 0xFFFF00, 0xFFFFFF
        ];

        static byte[] CreateDefaultGammaRamp()
        {
            var r = new byte[256 * 3 * 2];
            for (int ch = 0; ch < 3; ch++)
            {
                for (int i = 0; i < 256; i++)
                {
                    ushort val = (ushort)(i << 8);
                    int off = (ch * 256 + i) * 2;
                    r[off] = (byte)val;
                    r[off + 1] = (byte)(val >> 8);
                }
            }

            return r;
        }
    }

    public static GdiState State
    {
        get
        {
            if (!E.State.TryGetValue("gdi32", out var s))
            {
                E.State["gdi32"] = s = new GdiState();
            }

            return (GdiState)s;
        }
    }

    public static GdiDc? GetDc(uint hdc)
    {
        if (hdc == ScreenDcHandle)
        {
            return State.ScreenDc;
        }

        return E.Handles.Get<GdiDc>(hdc);
    }

    public static GdiObject? GetObj(uint h)
    {
        if (h == ScreenDcHandle)
        {
            return State.ScreenDc;
        }

        return E.Handles.Get<GdiObject>(h);
    }
}
