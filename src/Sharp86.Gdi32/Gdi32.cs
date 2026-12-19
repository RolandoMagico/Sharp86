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
    public const int WHITE_BRUSH = 0;
    public const int LTGRAY_BRUSH = 1;
    public const int GRAY_BRUSH = 2;
    public const int DKGRAY_BRUSH = 3;
    public const int BLACK_BRUSH = 4;
    public const int NULL_BRUSH = 5;
    public const int HOLLOW_BRUSH = 5;
    public const int WHITE_PEN = 6;
    public const int BLACK_PEN = 7;
    public const int NULL_PEN = 8;
    public const int OEM_FIXED_FONT = 10;
    public const int ANSI_FIXED_FONT = 11;
    public const int ANSI_VAR_FONT = 12;
    public const int SYSTEM_FONT = 13;
    public const int DEVICE_DEFAULT_FONT = 14;
    public const int DEFAULT_PALETTE = 15;
    public const int SYSTEM_FIXED_FONT = 16;
    public const int DEFAULT_GUI_FONT = 17;
    public const int DC_BRUSH = 18;
    public const int DC_PEN = 19;

    // Object types (GetObjectType)
    public const uint OBJ_PEN = 1;
    public const uint OBJ_BRUSH = 2;
    public const uint OBJ_DC = 3;
    public const uint OBJ_METADC = 4;
    public const uint OBJ_PAL = 5;
    public const uint OBJ_FONT = 6;
    public const uint OBJ_BITMAP = 7;
    public const uint OBJ_REGION = 8;
    public const uint OBJ_METAFILE = 9;
    public const uint OBJ_MEMDC = 10;
    public const uint OBJ_EXTPEN = 11;
    public const uint OBJ_ENHMETADC = 12;
    public const uint OBJ_ENHMETAFILE = 13;
    public const uint OBJ_COLORSPACE = 14;

    // Pen styles
    public const uint PS_SOLID = 0;
    public const uint PS_DASH = 1;
    public const uint PS_DOT = 2;
    public const uint PS_DASHDOT = 3;
    public const uint PS_DASHDOTDOT = 4;
    public const uint PS_NULL = 5;
    public const uint PS_INSIDEFRAME = 6;
    public const uint PS_USERSTYLE = 7;
    public const uint PS_ALTERNATE = 8;
    public const uint PS_STYLE_MASK = 0xF;

    // Brush styles
    public const uint BS_SOLID = 0;
    public const uint BS_NULL = 1;
    public const uint BS_HOLLOW = 1;
    public const uint BS_HATCHED = 2;
    public const uint BS_PATTERN = 3;
    public const uint BS_INDEXED = 4;
    public const uint BS_DIBPATTERN = 5;
    public const uint BS_DIBPATTERNPT = 6;
    public const uint BS_PATTERN8X8 = 7;
    public const uint BS_DIBPATTERN8X8 = 8;

    // Background / PolyFill / Map / Graphics modes
    public const int TRANSPARENT = 1;
    public const int OPAQUE = 2;
    public const int ALTERNATE = 1;
    public const int WINDING = 2;
    public const int MM_TEXT = 1;
    public const int MM_LOMETRIC = 2;
    public const int MM_HIMETRIC = 3;
    public const int MM_LOENGLISH = 4;
    public const int MM_HIENGLISH = 5;
    public const int MM_TWIPS = 6;
    public const int MM_ISOTROPIC = 7;
    public const int MM_ANISOTROPIC = 8;
    public const int GM_COMPATIBLE = 1;
    public const int GM_ADVANCED = 2;
    public const int MWT_IDENTITY = 1;
    public const int MWT_LEFTMULTIPLY = 2;
    public const int MWT_RIGHTMULTIPLY = 3;
    public const int AD_COUNTERCLOCKWISE = 1;
    public const int AD_CLOCKWISE = 2;
    public const int BLACKONWHITE = 1;
    public const int WHITEONBLACK = 2;
    public const int COLORONCOLOR = 3;
    public const int HALFTONE = 4;

    // Regions
    public const int RGN_ERROR = 0;
    public const int NULLREGION = 1;
    public const int SIMPLEREGION = 2;
    public const int COMPLEXREGION = 3;
    public const int RGN_AND = 1;
    public const int RGN_OR = 2;
    public const int RGN_XOR = 3;
    public const int RGN_DIFF = 4;
    public const int RGN_COPY = 5;

    // DIB
    public const uint DIB_RGB_COLORS = 0;
    public const uint DIB_PAL_COLORS = 1;
    public const uint BI_RGB = 0;
    public const uint BI_RLE8 = 1;
    public const uint BI_RLE4 = 2;
    public const uint BI_BITFIELDS = 3;

    // Text alignment & ExtTextOut
    public const uint TA_NOUPDATECP = 0;
    public const uint TA_UPDATECP = 1;
    public const uint TA_LEFT = 0;
    public const uint TA_RIGHT = 2;
    public const uint TA_CENTER = 6;
    public const uint TA_TOP = 0;
    public const uint TA_BOTTOM = 8;
    public const uint TA_BASELINE = 24;
    public const uint ETO_OPAQUE = 2;
    public const uint ETO_CLIPPED = 4;

    // Path point types
    public const byte PT_CLOSEFIGURE = 0x01;
    public const byte PT_LINETO = 0x02;
    public const byte PT_BEZIERTO = 0x04;
    public const byte PT_MOVETO = 0x06;

    // Raster ops (ROP2)
    public const int R2_BLACK = 1;
    public const int R2_NOTMERGEPEN = 2;
    public const int R2_MASKNOTPEN = 3;
    public const int R2_NOTCOPYPEN = 4;
    public const int R2_MASKPENNOT = 5;
    public const int R2_NOT = 6;
    public const int R2_XORPEN = 7;
    public const int R2_NOTMASKPEN = 8;
    public const int R2_MASKPEN = 9;
    public const int R2_NOTXORPEN = 10;
    public const int R2_NOP = 11;
    public const int R2_MERGENOTPEN = 12;
    public const int R2_COPYPEN = 13;
    public const int R2_MERGEPENNOT = 14;
    public const int R2_MERGEPEN = 15;
    public const int R2_WHITE = 16;

    // Raster ops (ROP3)
    public const uint SRCCOPY = 0x00CC0020;
    public const uint SRCPAINT = 0x00EE0086;
    public const uint SRCAND = 0x008800C6;
    public const uint SRCINVERT = 0x00660046;
    public const uint SRCERASE = 0x00440328;
    public const uint NOTSRCCOPY = 0x00330008;
    public const uint NOTSRCERASE = 0x001100A6;
    public const uint MERGECOPY = 0x00C000CA;
    public const uint MERGEPAINT = 0x00BB0226;
    public const uint PATCOPY = 0x00F00021;
    public const uint PATPAINT = 0x00FB0A09;
    public const uint PATINVERT = 0x005A0049;
    public const uint DSTINVERT = 0x00550009;
    public const uint BLACKNESS = 0x00000042;
    public const uint WHITENESS = 0x00FF0062;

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
        public int Width => this.Right - this.Left;
        public int Height => this.Bottom - this.Top;
        public bool IsEmpty => this.Right <= this.Left || this.Bottom <= this.Top;

        public bool Contains(int x, int y) => x >= this.Left && x < this.Right && y >= this.Top && y < this.Bottom;

        public GdiRect Normalized() => new(Math.Min(this.Left, this.Right), Math.Min(this.Top, this.Bottom), Math.Max(this.Left, this.Right), Math.Max(this.Top, this.Bottom));

        public GdiRect Offset(int dx, int dy) => new(this.Left + dx, this.Top + dy, this.Right + dx, this.Bottom + dy);

        public GdiRect Intersect(GdiRect o) => new(Math.Max(this.Left, o.Left), Math.Max(this.Top, o.Top), Math.Min(this.Right, o.Right), Math.Min(this.Bottom, o.Bottom));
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

            this.Stock[WHITE_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0xFFFFFF });
            this.Stock[LTGRAY_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0xC0C0C0 });
            this.Stock[GRAY_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0x808080 });
            this.Stock[DKGRAY_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0x404040 });
            this.Stock[BLACK_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0x000000 });
            this.Stock[NULL_BRUSH] = Reg(new GdiBrush { Style = BS_NULL });

            this.Stock[WHITE_PEN] = Reg(new GdiPen { Style = PS_SOLID, Width = 1, Color = 0xFFFFFF });
            this.Stock[BLACK_PEN] = Reg(new GdiPen { Style = PS_SOLID, Width = 1, Color = 0x000000 });
            this.Stock[NULL_PEN] = Reg(new GdiPen { Style = PS_NULL });

            this.Stock[OEM_FIXED_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "Terminal", PitchAndFamily = 0x31 });
            this.Stock[ANSI_FIXED_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "Courier", PitchAndFamily = 0x31 });
            this.Stock[ANSI_VAR_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "MS Sans Serif", PitchAndFamily = 0x22 });
            this.Stock[SYSTEM_FONT] = Reg(new GdiFont { Height = 16, Width = 8, Weight = 700, FaceName = "System", PitchAndFamily = 0x22 });
            this.Stock[DEVICE_DEFAULT_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "System", PitchAndFamily = 0x22 });
            this.Stock[SYSTEM_FIXED_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "Fixedsys", PitchAndFamily = 0x31 });
            this.Stock[DEFAULT_GUI_FONT] = Reg(new GdiFont { Height = 16, Width = 8, FaceName = "MS Shell Dlg", PitchAndFamily = 0x22 });

            this.Stock[DEFAULT_PALETTE] = Reg(new GdiPalette { Entries = CreateDefault20Palette() });
            this.Stock[DC_BRUSH] = Reg(new GdiBrush { Style = BS_SOLID, Color = 0xFFFFFF });
            this.Stock[DC_PEN] = Reg(new GdiPen { Style = PS_SOLID, Width = 1, Color = 0x000000 });

            this.DefaultMonoBitmap = new GdiBitmap { Width = 1, Height = 1, Planes = 1, BitsPerPixel = 1, IsStock = true };
            this.DefaultMonoBitmap.Handle = E.Handles.Add(this.DefaultMonoBitmap);

            var screenBmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32, IsStock = true };
            this.ScreenDc = new GdiDc { Handle = ScreenDcHandle, IsScreen = true, IsStock = true };
            this.InitDcDefaults(this.ScreenDc, screenBmp);
        }

        public void InitDcDefaults(GdiDc dc, GdiBitmap bmp)
        {
            dc.S.Pen = (GdiPen)E.Handles.Get(this.Stock[BLACK_PEN])!;
            dc.S.Brush = (GdiBrush)E.Handles.Get(this.Stock[WHITE_BRUSH])!;
            dc.S.Font = (GdiFont)E.Handles.Get(this.Stock[SYSTEM_FONT])!;
            dc.S.Palette = (GdiPalette)E.Handles.Get(this.Stock[DEFAULT_PALETTE])!;
            dc.S.Bitmap = bmp;
        }

        private static uint[] CreateDefault20Palette() =>
        [
            0x000000, 0x000080, 0x008000, 0x008080, 0x800000, 0x800080, 0x808000, 0xC0C0C0,
            0xC0DCC0, 0xF0CAA6, 0xF0FBFF, 0xA4A0A0, 0x808080, 0x0000FF, 0x00FF00, 0x00FFFF,
            0xFF0000, 0xFF00FF, 0xFFFF00, 0xFFFFFF,
        ];

        private static byte[] CreateDefaultGammaRamp()
        {
            var r = new byte[256 * 3 * 2];
            for (int ch = 0; ch < 3; ch++)
            {
                for (int i = 0; i < 256; i++)
                {
                    ushort val = (ushort)(i << 8);
                    int off = ((ch * 256) + i) * 2;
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
