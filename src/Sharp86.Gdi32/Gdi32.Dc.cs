using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll: device contexts and their attributes.</summary>
public static partial class Gdi32
{
    [Export]
    public static bool CancelDC(uint hdc) => GetDc(hdc) != null;

    [Export]
    public static uint CreateCompatibleDC(uint hdc)
    {
        if (hdc != 0 && GetDc(hdc) == null)
        {
            return 0;
        }

        var dc = new GdiDc { IsMemory = true };
        State.InitDcDefaults(dc, State.DefaultMonoBitmap);
        dc.Handle = E.Handles.Add(dc);
        Trace($"CreateCompatibleDC(0x{hdc:X}) -> 0x{dc.Handle:X}");
        return dc.Handle;
    }

    [Export]
    public static uint CreateDCA(uint pDriver, uint pDevice, uint pOutput, uint pInitData)
    {
        var bmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32 };
        var dc = new GdiDc();
        State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        Trace($"CreateDCA(\"{A(pDriver)}\", \"{A(pDevice)}\") -> 0x{dc.Handle:X}");
        return dc.Handle;
    }

    [Export]
    public static uint CreateDCW(uint pDriver, uint pDevice, uint pOutput, uint pInitData)
    {
        var bmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32 };
        var dc = new GdiDc();
        State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        Trace($"CreateDCW(\"{U(pDriver)}\", \"{U(pDevice)}\") -> 0x{dc.Handle:X}");
        return dc.Handle;
    }

    [Export]
    public static uint CreateICA(uint pDriver, uint pDevice, uint pOutput, uint pInitData) =>
        CreateDCA(pDriver, pDevice, pOutput, pInitData);

    [Export]
    public static uint CreateICW(uint pDriver, uint pDevice, uint pOutput, uint pInitData) =>
        CreateDCW(pDriver, pDevice, pOutput, pInitData);

    [Export]
    public static bool DeleteDC(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || dc.IsScreen)
        {
            return false;
        }

        Trace($"DeleteDC(0x{hdc:X})");
        return E.Handles.Close(hdc);
    }

    [Export]
    public static bool GdiFlush() => true;

    [Export]
    public static uint GdiGetBatchLimit() => State.BatchLimit;

    [Export]
    public static uint GdiSetBatchLimit(uint limit)
    {
        uint old = State.BatchLimit;
        State.BatchLimit = limit == 0 ? 20u : limit;
        return old;
    }

    [Export]
    public static uint GetBkColor(uint hdc) => GetDc(hdc)?.S.BkColor ?? CLR_INVALID;

    [Export]
    public static int GetBkMode(uint hdc) => GetDc(hdc)?.S.BkMode ?? 0;

    [Export]
    public static uint GetBoundsRect(uint hdc, uint pRect, uint flags)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        if (pRect != 0)
        {
            WriteRect(pRect, dc.BoundsRect);
        }

        if ((flags & 0x8000) != 0)
        {
            dc.BoundsRect = new(0, 0, 0, 0);
        }

        return dc.BoundsRect.IsEmpty ? 1u : 2u; // DCB_RESET / DCB_SET
    }

    [Export]
    public static bool GetBrushOrgEx(uint hdc, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null || ppt == 0)
        {
            return false;
        }

        WritePoint(ppt, dc.S.BrushOrgX, dc.S.BrushOrgY);
        return true;
    }

    [Export]
    public static uint GetDCBrushColor(uint hdc) => GetDc(hdc)?.S.DcBrushColor ?? CLR_INVALID;

    [Export]
    public static bool GetDCOrgEx(uint hdc, uint ppt)
    {
        if (GetDc(hdc) == null || ppt == 0)
        {
            return false;
        }

        WritePoint(ppt, 0, 0);
        return true;
    }

    [Export]
    public static uint GetDCPenColor(uint hdc) => GetDc(hdc)?.S.DcPenColor ?? CLR_INVALID;

    [Export]
    public static int GetDeviceCaps(uint hdc, int index)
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

    [Export]
    public static uint GetLayout(uint hdc) => GetDc(hdc)?.S.Layout ?? HGDI_ERROR;

    [Export]
    public static int GetPolyFillMode(uint hdc) => GetDc(hdc)?.S.PolyFillMode ?? 0;

    [Export]
    public static int GetROP2(uint hdc) => GetDc(hdc)?.S.Rop2 ?? 0;

    [Export]
    public static int GetStretchBltMode(uint hdc) => GetDc(hdc)?.S.StretchBltMode ?? 0;

    [Export]
    public static uint GetTextColor(uint hdc) => GetDc(hdc)?.S.TextColor ?? CLR_INVALID;

    [Export]
    public static uint ResetDCA(uint hdc, uint pDevMode) => GetDc(hdc) != null ? hdc : 0;

    [Export]
    public static uint ResetDCW(uint hdc, uint pDevMode) => GetDc(hdc) != null ? hdc : 0;

    [Export]
    public static bool RestoreDC(uint hdc, int nSavedDC)
    {
        var dc = GetDc(hdc);
        if (dc == null || dc.Saved.Count == 0)
        {
            return false;
        }

        int target = nSavedDC < 0 ? dc.Saved.Count + nSavedDC + 1 : nSavedDC;
        if (target < 1 || target > dc.Saved.Count)
        {
            return false;
        }

        while (dc.Saved.Count > target)
        {
            dc.Saved.Pop();
        }

        dc.S = dc.Saved.Pop();
        return true;
    }

    [Export]
    public static int SaveDC(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        dc.Saved.Push(dc.S.Clone());
        return dc.Saved.Count;
    }

    [Export]
    public static uint SetBkColor(uint hdc, uint color)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return CLR_INVALID;
        }

        uint prev = dc.S.BkColor;
        dc.S.BkColor = color & 0x00FFFFFFu;
        return prev;
    }

    [Export]
    public static int SetBkMode(uint hdc, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || mode is not (TRANSPARENT or OPAQUE))
        {
            return 0;
        }

        int prev = dc.S.BkMode;
        dc.S.BkMode = mode;
        return prev;
    }

    [Export]
    public static uint SetBoundsRect(uint hdc, uint pRect, uint flags)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return 0;
        }

        uint prev = dc.BoundsFlags;
        if ((flags & 0x8000) != 0)
        {
            dc.BoundsRect = new(0, 0, 0, 0); // DCB_RESET
        }

        if (pRect != 0 && (flags & 0x0001) != 0)
        {
            dc.BoundsRect = ReadRect(pRect);
        }

        dc.BoundsFlags = flags & 0xFFFF;
        return prev;
    }

    [Export]
    public static bool SetBrushOrgEx(uint hdc, int x, int y, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        if (ppt != 0)
        {
            WritePoint(ppt, dc.S.BrushOrgX, dc.S.BrushOrgY);
        }

        dc.S.BrushOrgX = x;
        dc.S.BrushOrgY = y;
        return true;
    }

    [Export]
    public static uint SetDCBrushColor(uint hdc, uint color)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return CLR_INVALID;
        }

        uint prev = dc.S.DcBrushColor;
        dc.S.DcBrushColor = color & 0x00FFFFFFu;
        return prev;
    }

    [Export]
    public static uint SetDCPenColor(uint hdc, uint color)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return CLR_INVALID;
        }

        uint prev = dc.S.DcPenColor;
        dc.S.DcPenColor = color & 0x00FFFFFFu;
        return prev;
    }

    [Export]
    public static uint SetLayout(uint hdc, uint layout)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return HGDI_ERROR;
        }

        uint prev = dc.S.Layout;
        dc.S.Layout = layout;
        return prev;
    }

    [Export]
    public static int SetPolyFillMode(uint hdc, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || mode is not (ALTERNATE or WINDING))
        {
            return 0;
        }

        int prev = dc.S.PolyFillMode;
        dc.S.PolyFillMode = mode;
        return prev;
    }

    [Export]
    public static int SetROP2(uint hdc, int rop2)
    {
        var dc = GetDc(hdc);
        if (dc == null || rop2 < R2_BLACK || rop2 > R2_WHITE)
        {
            return 0;
        }

        int prev = dc.S.Rop2;
        dc.S.Rop2 = rop2;
        return prev;
    }

    [Export]
    public static int SetStretchBltMode(uint hdc, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || mode < 1 || mode > 4)
        {
            return 0;
        }

        int prev = dc.S.StretchBltMode;
        dc.S.StretchBltMode = mode;
        return prev;
    }

    [Export]
    public static uint SetTextColor(uint hdc, uint color)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return CLR_INVALID;
        }

        uint prev = dc.S.TextColor;
        dc.S.TextColor = color & 0x00FFFFFFu;
        return prev;
    }
}
