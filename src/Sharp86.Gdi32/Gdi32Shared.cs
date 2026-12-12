using Sharp86.Core;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Gdi32;

/// <summary>Shared state, GDI objects, constants, structs and helpers of gdi32.dll (no exports).</summary>
public static partial class Gdi32Shared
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

    public static void Trace(string message) { if (E.Options.Trace) E.Log("[gdi32] " + message); }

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
        M.Write32(p, (uint)r.Left); M.Write32(p + 4, (uint)r.Top);
        M.Write32(p + 8, (uint)r.Right); M.Write32(p + 12, (uint)r.Bottom);
    }
    public static GdiPoint ReadPoint(uint p) => new((int)M.Read32(p), (int)M.Read32(p + 4));
    public static void WritePoint(uint p, int x, int y) { M.Write32(p, (uint)x); M.Write32(p + 4, (uint)y); }
    public static void WriteSize(uint p, int cx, int cy) { M.Write32(p, (uint)cx); M.Write32(p + 4, (uint)cy); }

    // ------------------------------------------------------------------ GDI Objects

    public abstract class GdiObject
    {
        public uint Handle;
        public bool IsStock;
        public abstract uint ObjectType { get; }
        public virtual void OnDelete() { }
    }

    public sealed class GdiPen : GdiObject
    {
        public override uint ObjectType => IsExt ? OBJ_EXTPEN : OBJ_PEN;
        public uint Style;
        public int Width;
        public uint Color; // COLORREF
        public bool IsExt;
        public uint BrushStyle;
        public uint Hatch;
        public bool IsNull => (Style & PS_STYLE_MASK) == PS_NULL;
    }

    public sealed class GdiBrush : GdiObject
    {
        public override uint ObjectType => OBJ_BRUSH;
        public uint Style;
        public uint Color; // COLORREF
        public uint Hatch;
        public GdiBitmap? Pattern;
        public bool IsNull => Style == BS_NULL;
    }

    public sealed class GdiFont : GdiObject
    {
        public override uint ObjectType => OBJ_FONT;
        public int Height = 16;
        public int Width;
        public int Escapement;
        public int Orientation;
        public int Weight = 400;
        public byte Italic;
        public byte Underline;
        public byte StrikeOut;
        public byte CharSet = 1; // DEFAULT_CHARSET
        public byte OutPrecision;
        public byte ClipPrecision;
        public byte Quality;
        public byte PitchAndFamily = 0x30; // FF_MODERN
        public string FaceName = "System";

        public int PixelHeight => Height == 0 ? 16 : Math.Max(1, Math.Abs(Height));
        public int CharWidth => Width != 0 ? Math.Max(1, Math.Abs(Width)) : Math.Max(1, (int)Math.Round(PixelHeight * 0.5));
        public bool IsBold => Weight >= 700;
    }

    public sealed class GdiPalette : GdiObject
    {
        public override uint ObjectType => OBJ_PAL;
        public uint[] Entries = []; // COLORREF (0x00BBGGRR)
    }

    public sealed class GdiBitmap : GdiObject
    {
        public override uint ObjectType => OBJ_BITMAP;
        public int Width;
        public int Height;
        public ushort Planes = 1;
        public ushort BitsPerPixel = 32;
        public int WidthBytes => ((Width * BitsPerPixel + 15) / 16) * 2;
        public int DimWidth, DimHeight;

        // Backing storage for non-DIBSection bitmaps (0xAARRGGBB, top-down, lazy)
        public uint[]? Pixels;

        // Backing storage for DIBSection (in guest memory)
        public bool IsDibSection;
        public uint DibBitsPtr;
        public int DibStride;
        public bool DibTopDown;
        public uint DibCompression;
        public uint MaskR = 0x00FF0000, MaskG = 0x0000FF00, MaskB = 0x000000FF;
        public uint[]? DibPalette; // BGRA 0xFFRRGGBB
        public bool OwnsGuestMemory;
        public uint DibSectionHandle;
        public uint DibSectionOffset;

        public uint[] EnsurePixels()
        {
            if (Pixels == null)
            {
                Pixels = new uint[Math.Max(1, Width * Height)];
                if (BitsPerPixel == 1) Array.Fill(Pixels, 0xFF000000u);
            }
            return Pixels;
        }

        public uint GetPixelBgra(int x, int y)
        {
            if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return 0;
            if (IsDibSection && DibBitsPtr != 0)
                return ReadDibPixel(x, y);
            if (Pixels == null) return BitsPerPixel == 1 ? 0xFF000000u : 0u;
            return Pixels[y * Width + x];
        }

        public void SetPixelBgra(int x, int y, uint bgra)
        {
            if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return;
            if (IsDibSection && DibBitsPtr != 0)
            {
                WriteDibPixel(x, y, bgra);
                return;
            }
            var px = EnsurePixels();
            px[y * Width + x] = BitsPerPixel == 1
                ? ((bgra & 0xFFFFFF) == 0 ? 0xFF000000u : 0xFFFFFFFFu)
                : bgra;
        }

        uint RowAddr(int y)
        {
            int row = DibTopDown ? y : (Height - 1 - y);
            return DibBitsPtr + (uint)(row * DibStride);
        }

        uint ReadDibPixel(int x, int y)
        {
            uint row = RowAddr(y);
            switch (BitsPerPixel)
            {
                case 32:
                    uint v32 = M.Read32(row + (uint)x * 4);
                    if (DibCompression == BI_BITFIELDS)
                        return UnpackBitfields(v32, MaskR, MaskG, MaskB);
                    return (v32 & 0xFF000000u) == 0 ? (v32 | 0xFF000000u) : v32;
                case 24:
                {
                    uint p = row + (uint)x * 3;
                    byte b = M.Read8(p), g = M.Read8(p + 1), r = M.Read8(p + 2);
                    return 0xFF000000u | ((uint)r << 16) | ((uint)g << 8) | b;
                }
                case 16:
                {
                    ushort v16 = M.Read16(row + (uint)x * 2);
                    return DibCompression == BI_BITFIELDS
                        ? UnpackBitfields(v16, MaskR, MaskG, MaskB)
                        : UnpackBitfields(v16, 0x7C00, 0x03E0, 0x001F);
                }
                case 8:
                    return PaletteColor(M.Read8(row + (uint)x));
                case 4:
                {
                    byte b = M.Read8(row + (uint)(x >> 1));
                    int idx = (x & 1) == 0 ? (b >> 4) & 0xF : b & 0xF;
                    return PaletteColor(idx);
                }
                case 1:
                {
                    byte b = M.Read8(row + (uint)(x >> 3));
                    int idx = (b >> (7 - (x & 7))) & 1;
                    return PaletteColor(idx);
                }
                default:
                    return 0xFF000000u;
            }
        }

        void WriteDibPixel(int x, int y, uint bgra)
        {
            uint row = RowAddr(y);
            switch (BitsPerPixel)
            {
                case 32:
                    M.Write32(row + (uint)x * 4, DibCompression == BI_BITFIELDS
                        ? PackBitfields(bgra, MaskR, MaskG, MaskB)
                        : bgra);
                    break;
                case 24:
                {
                    uint p = row + (uint)x * 3;
                    M.Write8(p, (byte)bgra);
                    M.Write8(p + 1, (byte)(bgra >> 8));
                    M.Write8(p + 2, (byte)(bgra >> 16));
                    break;
                }
                case 16:
                {
                    uint v = DibCompression == BI_BITFIELDS
                        ? PackBitfields(bgra, MaskR, MaskG, MaskB)
                        : PackBitfields(bgra, 0x7C00, 0x03E0, 0x001F);
                    M.Write16(row + (uint)x * 2, (ushort)v);
                    break;
                }
                case 8:
                    M.Write8(row + (uint)x, (byte)NearestPaletteIndex(bgra));
                    break;
                case 4:
                {
                    uint p = row + (uint)(x >> 1);
                    byte old = M.Read8(p);
                    byte idx = (byte)(NearestPaletteIndex(bgra) & 0xF);
                    M.Write8(p, (byte)((x & 1) == 0 ? ((old & 0x0F) | (idx << 4)) : ((old & 0xF0) | idx)));
                    break;
                }
                case 1:
                {
                    uint p = row + (uint)(x >> 3);
                    byte old = M.Read8(p);
                    int bit = 7 - (x & 7);
                    int idx = NearestPaletteIndex(bgra) & 1;
                    M.Write8(p, (byte)(idx != 0 ? (old | (1 << bit)) : (old & ~(1 << bit))));
                    break;
                }
            }
        }

        uint PaletteColor(int idx)
        {
            if (DibPalette != null && (uint)idx < (uint)DibPalette.Length) return DibPalette[idx];
            if (BitsPerPixel == 1) return idx == 0 ? 0xFF000000u : 0xFFFFFFFFu;
            uint g = (uint)(idx & 0xFF);
            return 0xFF000000u | (g << 16) | (g << 8) | g;
        }

        int NearestPaletteIndex(uint bgra)
        {
            if (DibPalette == null || DibPalette.Length == 0)
            {
                int lum = ((int)((bgra >> 16) & 0xFF) * 77 + (int)((bgra >> 8) & 0xFF) * 150 + (int)(bgra & 0xFF) * 29) >> 8;
                return BitsPerPixel == 1 ? (lum >= 128 ? 1 : 0) : lum;
            }
            int r = (int)((bgra >> 16) & 0xFF), g = (int)((bgra >> 8) & 0xFF), b = (int)(bgra & 0xFF);
            int best = 0, bestDist = int.MaxValue;
            for (int i = 0; i < DibPalette.Length; i++)
            {
                uint c = DibPalette[i];
                int dr = r - (int)((c >> 16) & 0xFF), dg = g - (int)((c >> 8) & 0xFF), db = b - (int)(c & 0xFF);
                int d = dr * dr + dg * dg + db * db;
                if (d < bestDist) { bestDist = d; best = i; if (d == 0) break; }
            }
            return best;
        }

        public override void OnDelete()
        {
            if (OwnsGuestMemory && DibBitsPtr != 0)
            {
                E.Space.Release(DibBitsPtr);
                DibBitsPtr = 0;
            }
        }
    }

    public sealed class GdiRegion : GdiObject
    {
        public override uint ObjectType => OBJ_REGION;
        public List<GdiRect> Rects = [];

        public GdiRegion() { }
        public GdiRegion(IEnumerable<GdiRect> rects) => Rects = rects.Where(r => !r.IsEmpty).ToList();

        public int Complexity => Rects.Count switch { 0 => NULLREGION, 1 => SIMPLEREGION, _ => COMPLEXREGION };

        public GdiRect Bounds
        {
            get
            {
                if (Rects.Count == 0) return new(0, 0, 0, 0);
                int l = int.MaxValue, t = int.MaxValue, r = int.MinValue, b = int.MinValue;
                foreach (var x in Rects)
                {
                    if (x.Left < l) l = x.Left;
                    if (x.Top < t) t = x.Top;
                    if (x.Right > r) r = x.Right;
                    if (x.Bottom > b) b = x.Bottom;
                }
                return new(l, t, r, b);
            }
        }

        public bool ContainsPoint(int x, int y)
        {
            for (int i = 0; i < Rects.Count; i++)
                if (Rects[i].Contains(x, y)) return true;
            return false;
        }

        public bool IntersectsRect(GdiRect r)
        {
            for (int i = 0; i < Rects.Count; i++)
                if (!Rects[i].Intersect(r).IsEmpty) return true;
            return false;
        }

        public GdiRegion Clone() => new(Rects);
    }

    public sealed class GdiEnhMetaFile : GdiObject
    {
        public override uint ObjectType => OBJ_ENHMETAFILE;
        public GdiRect Bounds;
        public byte[] Data = [];
    }

    public sealed class GdiMetaFile : GdiObject
    {
        public override uint ObjectType => OBJ_METAFILE;
        public byte[] Data = [];
    }

    public struct PathPoint
    {
        public int X, Y;
        public byte Type; // PT_MOVETO, PT_LINETO, PT_BEZIERTO, optionally | PT_CLOSEFIGURE
    }

    public sealed class GdiDcState
    {
        public GdiPen Pen = null!;
        public GdiBrush Brush = null!;
        public GdiFont Font = null!;
        public GdiBitmap Bitmap = null!;
        public GdiPalette Palette = null!;
        public GdiRegion? ClipRegion;

        public uint TextColor = 0x000000;
        public uint BkColor = 0xFFFFFF;
        public int BkMode = OPAQUE;
        public uint DcBrushColor = 0xFFFFFF;
        public uint DcPenColor = 0x000000;
        public int Rop2 = R2_COPYPEN;
        public int PolyFillMode = ALTERNATE;
        public int StretchBltMode = BLACKONWHITE;
        public int MapMode = MM_TEXT;
        public uint TextAlign = TA_LEFT | TA_TOP;
        public int TextCharExtra;
        public int TextBreakExtra, TextBreakCount;
        public int GraphicsMode = GM_COMPATIBLE;
        public int ArcDirection = AD_COUNTERCLOCKWISE;
        public uint Layout;
        public float MiterLimit = 10f;

        public int CurX, CurY;
        public int WinOrgX, WinOrgY, WinExtX = 1, WinExtY = 1;
        public int VpOrgX, VpOrgY, VpExtX = 1, VpExtY = 1;
        public int BrushOrgX, BrushOrgY;
        public float M11 = 1f, M12, M21, M22 = 1f, Dx, Dy;

        public GdiDcState Clone()
        {
            var c = (GdiDcState)MemberwiseClone();
            c.ClipRegion = ClipRegion?.Clone();
            return c;
        }
    }

    public sealed class GdiDc : GdiObject
    {
        public bool IsMemory;
        public bool IsScreen;
        public bool IsMeta;
        public bool IsEnhMeta;
        public override uint ObjectType => IsMemory ? OBJ_MEMDC : IsEnhMeta ? OBJ_ENHMETADC : IsMeta ? OBJ_METADC : OBJ_DC;
        public GdiDcState S = new();
        public readonly Stack<GdiDcState> Saved = new();
        public int PixelFormat;

        // Path recording
        public bool PathOpen;
        public bool PathReady;
        public readonly List<PathPoint> PathPoints = [];

        // Bounds accumulation
        public GdiRect BoundsRect;
        public uint BoundsFlags;

        // Metafile recording backing
        public string? MetaFilePath;
        public GdiRect MetaBounds;

        public GdiBitmap Surface => S.Bitmap;

        public GdiPoint LpToDp(int lx, int ly)
        {
            double wx = lx, wy = ly;
            if (S.GraphicsMode == GM_ADVANCED)
            {
                double nx = wx * S.M11 + wy * S.M21 + S.Dx;
                double ny = wx * S.M12 + wy * S.M22 + S.Dy;
                wx = nx; wy = ny;
            }
            int dx = S.WinExtX != 0
                ? (int)Math.Round((wx - S.WinOrgX) * S.VpExtX / S.WinExtX + S.VpOrgX)
                : (int)Math.Round(wx - S.WinOrgX + S.VpOrgX);
            int dy = S.WinExtY != 0
                ? (int)Math.Round((wy - S.WinOrgY) * S.VpExtY / S.WinExtY + S.VpOrgY)
                : (int)Math.Round(wy - S.WinOrgY + S.VpOrgY);
            if ((S.Layout & 1) != 0) // LAYOUT_RTL
                dx = Surface.Width - 1 - dx;
            return new(dx, dy);
        }

        public GdiPoint DpToLp(int dx, int dy)
        {
            if ((S.Layout & 1) != 0)
                dx = Surface.Width - 1 - dx;
            double wx = S.VpExtX != 0 ? (double)(dx - S.VpOrgX) * S.WinExtX / S.VpExtX + S.WinOrgX : dx;
            double wy = S.VpExtY != 0 ? (double)(dy - S.VpOrgY) * S.WinExtY / S.VpExtY + S.WinOrgY : dy;
            if (S.GraphicsMode == GM_ADVANCED)
            {
                double det = (double)S.M11 * S.M22 - (double)S.M12 * S.M21;
                if (Math.Abs(det) > 1e-9)
                {
                    double tx = wx - S.Dx, ty = wy - S.Dy;
                    double lx = (tx * S.M22 - ty * S.M21) / det;
                    double ly = (ty * S.M11 - tx * S.M12) / det;
                    return new((int)Math.Round(lx), (int)Math.Round(ly));
                }
            }
            return new((int)Math.Round(wx), (int)Math.Round(wy));
        }

        public uint ResolveBrushColor() => S.Brush.Handle == State.Stock[DC_BRUSH] ? S.DcBrushColor : S.Brush.Color;
        public uint ResolvePenColor() => S.Pen.Handle == State.Stock[DC_PEN] ? S.DcPenColor : S.Pen.Color;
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
            uint Reg(GdiObject o) { o.IsStock = true; o.Handle = E.Handles.Add(o); return o.Handle; }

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
                for (int i = 0; i < 256; i++)
                {
                    ushort val = (ushort)(i << 8);
                    int off = (ch * 256 + i) * 2;
                    r[off] = (byte)val;
                    r[off + 1] = (byte)(val >> 8);
                }
            return r;
        }
    }

    public static GdiState State
    {
        get
        {
            if (!E.State.TryGetValue("gdi32", out var s))
                E.State["gdi32"] = s = new GdiState();
            return (GdiState)s;
        }
    }

    public static GdiDc? GetDc(uint hdc)
    {
        if (hdc == ScreenDcHandle) return State.ScreenDc;
        return E.Handles.Get<GdiDc>(hdc);
    }

    public static GdiObject? GetObj(uint h)
    {
        if (h == ScreenDcHandle) return State.ScreenDc;
        return E.Handles.Get<GdiObject>(h);
    }

    // ------------------------------------------------------------------ DIB / Bitfield helpers

    public static uint UnpackBitfields(uint raw, uint maskR, uint maskG, uint maskB)
    {
        static uint Extract(uint v, uint m)
        {
            if (m == 0) return 0;
            int shift = System.Numerics.BitOperations.TrailingZeroCount(m);
            int bits = System.Numerics.BitOperations.PopCount(m);
            uint val = (v & m) >> shift;
            return bits >= 8 ? (val >> (bits - 8)) & 0xFF : (val * 255u / Math.Max(1u, (1u << bits) - 1));
        }
        return 0xFF000000u | (Extract(raw, maskR) << 16) | (Extract(raw, maskG) << 8) | Extract(raw, maskB);
    }

    public static uint PackBitfields(uint bgra, uint maskR, uint maskG, uint maskB)
    {
        static uint Insert(uint c, uint m)
        {
            if (m == 0) return 0;
            int shift = System.Numerics.BitOperations.TrailingZeroCount(m);
            int bits = System.Numerics.BitOperations.PopCount(m);
            uint max = (1u << bits) - 1;
            uint v = (c * max + 127) / 255;
            return (v << shift) & m;
        }
        return Insert((bgra >> 16) & 0xFF, maskR) | Insert((bgra >> 8) & 0xFF, maskG) | Insert(bgra & 0xFF, maskB);
    }

    public struct DibHeaderInfo
    {
        public int Width;
        public int Height;
        public bool TopDown;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint ClrUsed;
        public uint MaskR, MaskG, MaskB;
        public int HeaderSize;
        public bool IsCore;
    }

    public static bool ReadDibHeader(uint pbmi, out DibHeaderInfo info)
    {
        info = default;
        if (pbmi == 0) return false;
        uint sz = M.Read32(pbmi);
        if (sz == 12) // BITMAPCOREHEADER
        {
            info.HeaderSize = 12;
            info.IsCore = true;
            info.Width = M.Read16(pbmi + 4);
            int h = M.Read16(pbmi + 6);
            info.Height = h;
            info.Planes = M.Read16(pbmi + 8);
            info.BitCount = M.Read16(pbmi + 10);
            return info.Width > 0 && info.Height > 0;
        }
        if (sz < 40) return false;
        info.HeaderSize = (int)sz;
        info.Width = (int)M.Read32(pbmi + 4);
        int rawH = (int)M.Read32(pbmi + 8);
        info.TopDown = rawH < 0;
        info.Height = Math.Abs(rawH);
        info.Planes = M.Read16(pbmi + 12);
        info.BitCount = M.Read16(pbmi + 14);
        info.Compression = M.Read32(pbmi + 16);
        info.ClrUsed = M.Read32(pbmi + 32);
        if (info.Compression == BI_BITFIELDS)
        {
            uint maskOff = sz >= 52 ? pbmi + 40 : pbmi + sz;
            info.MaskR = M.Read32(maskOff);
            info.MaskG = M.Read32(maskOff + 4);
            info.MaskB = M.Read32(maskOff + 8);
            if (sz == 40) info.HeaderSize += 12;
        }
        else if (info.BitCount == 16)
        {
            info.MaskR = 0x7C00; info.MaskG = 0x03E0; info.MaskB = 0x001F;
        }
        else if (info.BitCount == 32)
        {
            info.MaskR = 0x00FF0000; info.MaskG = 0x0000FF00; info.MaskB = 0x000000FF;
        }
        return info.Width > 0 && info.Height > 0;
    }

    public static uint[]? ReadDibPalette(GdiDc? dc, uint pbmi, in DibHeaderInfo info, uint usage)
    {
        if (info.BitCount > 8) return null;
        int nColors = info.ClrUsed != 0 ? (int)Math.Min(info.ClrUsed, 256u) : (1 << info.BitCount);
        uint palPtr = pbmi + (uint)info.HeaderSize;
        var pal = new uint[nColors];
        for (int i = 0; i < nColors; i++)
        {
            if (usage == DIB_PAL_COLORS)
            {
                int idx = M.Read16(palPtr + (uint)i * 2);
                var p = dc?.S.Palette.Entries;
                pal[i] = p != null && (uint)idx < (uint)p.Length ? ColorRefToBgra(p[idx]) : 0xFF000000u;
            }
            else if (info.IsCore)
            {
                uint p = palPtr + (uint)i * 3;
                pal[i] = 0xFF000000u | ((uint)M.Read8(p + 2) << 16) | ((uint)M.Read8(p + 1) << 8) | M.Read8(p);
            }
            else
            {
                uint q = M.Read32(palPtr + (uint)i * 4);
                pal[i] = 0xFF000000u | (q & 0x00FFFFFFu);
            }
        }
        return pal;
    }

    public static int DibStrideBytes(int width, int bpp) => ((width * bpp + 31) / 32) * 4;
}
