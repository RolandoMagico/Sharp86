using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ddraw.dll: the IDirectDraw interfaces.</content>
public static partial class Ddraw
{
    /// <summary>Changes the display mode (IDirectDraw2 and later: with refresh rate and flags).</summary>
    [ComMethod("IDirectDraw2", "SetDisplayMode")]
    [ComMethod("IDirectDraw4", "SetDisplayMode")]
    [ComMethod("IDirectDraw7", "SetDisplayMode")]
    public static uint IDirectDraw2_SetDisplayMode(uint self, uint width, uint height, uint bpp, uint refreshRate, uint flags)
    {
        var dd = Draw(self);
        if (dd == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        if (!User32.IsSupportedMode((int)width, (int)height, (int)bpp))
        {
            return DDERR_INVALIDMODE;
        }

        User32.SetScreenMode((int)width, (int)height, (int)bpp);
        dd.ModeChanged = true;
        Trace($"SetDisplayMode({width}x{height}x{bpp})");
        if (dd.Exclusive && User32.Win(dd.CoopHwnd) is { } w && !w.IsChildWindow)
        {
            User32.SetWindowPosCore(w, User32.HWND_TOP, 0, 0, (int)width, (int)height, User32.SWP_NOACTIVATE);
        }

        return DD_OK;
    }

    /// <summary>Compacts video memory (nothing to do).</summary>
    [ComMethod("IDirectDraw", "Compact")]
    [ComMethod("IDirectDraw2", "Compact")]
    [ComMethod("IDirectDraw4", "Compact")]
    [ComMethod("IDirectDraw7", "Compact")]
    public static uint IDirectDraw_Compact(uint self) => DD_OK;

    /// <summary>Creates a clipper.</summary>
    [ComMethod("IDirectDraw", "CreateClipper")]
    [ComMethod("IDirectDraw2", "CreateClipper")]
    [ComMethod("IDirectDraw4", "CreateClipper")]
    [ComMethod("IDirectDraw7", "CreateClipper")]
    public static uint IDirectDraw_CreateClipper(uint self, uint flags, uint ppClipper, uint outer)
    {
        if (ppClipper == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        if (outer != 0)
        {
            return DDERR_NOAGGREGATION;
        }

        M.Write32(ppClipper, E.Com.Expose(new Clipper(), "IDirectDrawClipper"));
        return DD_OK;
    }

    /// <summary>Creates a palette from PALETTEENTRY values.</summary>
    [ComMethod("IDirectDraw", "CreatePalette")]
    [ComMethod("IDirectDraw2", "CreatePalette")]
    [ComMethod("IDirectDraw4", "CreatePalette")]
    [ComMethod("IDirectDraw7", "CreatePalette")]
    public static uint IDirectDraw_CreatePalette(uint self, uint flags, uint entries, uint ppPalette, uint outer)
    {
        if (ppPalette == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        if (outer != 0)
        {
            return DDERR_NOAGGREGATION;
        }

        var p = new Palette { Caps = flags };
        int count = (flags & DDPCAPS_4BIT) != 0 ? 16 : (flags & 0x2) != 0 ? 4 : (flags & 0x800) != 0 ? 2 : 256;
        for (int i = 0; i < count && entries != 0; i++)
        {
            p.Entries[i] = M.Read32(entries + ((uint)i * 4));
        }

        M.Write32(ppPalette, E.Com.Expose(p, "IDirectDrawPalette"));
        return DD_OK;
    }

    /// <summary>Creates a surface: the primary surface (optionally with back buffers), off-screen surfaces, textures or z-buffers.</summary>
    [ComMethod("IDirectDraw", "CreateSurface")]
    [ComMethod("IDirectDraw2", "CreateSurface")]
    [ComMethod("IDirectDraw4", "CreateSurface")]
    [ComMethod("IDirectDraw7", "CreateSurface")]
    public static uint IDirectDraw_CreateSurface(uint self, uint desc, uint ppSurface, uint outer) => CreateSurfaceCore(self, desc, ppSurface, outer);

    /// <summary>Duplicates a surface (not supported).</summary>
    [ComMethod("IDirectDraw", "DuplicateSurface")]
    [ComMethod("IDirectDraw2", "DuplicateSurface")]
    [ComMethod("IDirectDraw4", "DuplicateSurface")]
    [ComMethod("IDirectDraw7", "DuplicateSurface")]
    public static uint IDirectDraw_DuplicateSurface(uint self, uint src, uint ppDup)
    {
        if (ppDup != 0)
        {
            M.Write32(ppDup, 0);
        }

        return DDERR_UNSUPPORTED;
    }

    /// <summary>Calls a callback for every display mode (8, 16 and 32 bit; 320x200 to 1920x1080).</summary>
    [ComMethod("IDirectDraw", "EnumDisplayModes")]
    [ComMethod("IDirectDraw2", "EnumDisplayModes")]
    [ComMethod("IDirectDraw4", "EnumDisplayModes")]
    [ComMethod("IDirectDraw7", "EnumDisplayModes")]
    public static uint IDirectDraw_EnumDisplayModes(uint self, uint flags, uint desc, uint context, uint callback)
    {
        if (callback == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        bool v2 = VersionOf(self) >= 4;
        int fw = 0, fh = 0, fbpp = 0;
        if (desc != 0)
        {
            uint f = M.Read32(desc + 4);
            if ((f & DDSD_WIDTH) != 0)
            {
                fw = (int)M.Read32(desc + 12);
            }

            if ((f & DDSD_HEIGHT) != 0)
            {
                fh = (int)M.Read32(desc + 8);
            }

            if ((f & DDSD_PIXELFORMAT) != 0)
            {
                fbpp = (int)M.Read32(desc + 72 + 12);
            }
        }

        uint d = E.ProcessHeap.Alloc(124, true);
        try
        {
            foreach (var (w, h, bpp) in User32.DisplayModes())
            {
                if ((fw != 0 && w != fw) || (fh != 0 && h != fh) || (fbpp != 0 && bpp != fbpp))
                {
                    continue;
                }

                WriteModeDesc(d, v2, w, h, bpp);
                if (E.CallGuest(callback, d, context) == 0)
                {
                    break; // DDENUMRET_CANCEL
                }
            }
        }
        finally
        {
            E.ProcessHeap.Free(d);
        }

        return DD_OK;
    }

    /// <summary>Enumerates existing surfaces (none are reported).</summary>
    [ComMethod("IDirectDraw", "EnumSurfaces")]
    [ComMethod("IDirectDraw2", "EnumSurfaces")]
    [ComMethod("IDirectDraw4", "EnumSurfaces")]
    [ComMethod("IDirectDraw7", "EnumSurfaces")]
    public static uint IDirectDraw_EnumSurfaces(uint self, uint flags, uint desc, uint context, uint callback) => DD_OK;

    /// <summary>Evaluates a display mode test (not supported).</summary>
    [ComMethod("IDirectDraw7", "EvaluateMode")]
    public static uint IDirectDraw_EvaluateMode(uint self, uint flags, uint pTimeout) => DDERR_UNSUPPORTED;

    /// <summary>Makes the GDI surface visible (nothing to do).</summary>
    [ComMethod("IDirectDraw", "FlipToGDISurface")]
    [ComMethod("IDirectDraw2", "FlipToGDISurface")]
    [ComMethod("IDirectDraw4", "FlipToGDISurface")]
    [ComMethod("IDirectDraw7", "FlipToGDISurface")]
    public static uint IDirectDraw_FlipToGDISurface(uint self) => DD_OK;

    /// <summary>Returns the amount of video memory (256 MB, 200 MB free).</summary>
    [ComMethod("IDirectDraw2", "GetAvailableVidMem")]
    [ComMethod("IDirectDraw4", "GetAvailableVidMem")]
    [ComMethod("IDirectDraw7", "GetAvailableVidMem")]
    public static uint IDirectDraw_GetAvailableVidMem(uint self, uint caps, uint pTotal, uint pFree)
    {
        if (pTotal != 0)
        {
            M.Write32(pTotal, 256u << 20);
        }

        if (pFree != 0)
        {
            M.Write32(pFree, 200u << 20);
        }

        return DD_OK;
    }

    /// <summary>Returns the capabilities of the (software) driver: blits, stretching, colour fills, colour keys, palettes.</summary>
    [ComMethod("IDirectDraw", "GetCaps")]
    [ComMethod("IDirectDraw2", "GetCaps")]
    [ComMethod("IDirectDraw4", "GetCaps")]
    [ComMethod("IDirectDraw7", "GetCaps")]
    public static uint IDirectDraw_GetCaps(uint self, uint driverCaps, uint helCaps)
    {
        // DDCAPS: dwSize, dwCaps, dwCaps2, dwCKeyCaps, dwFXCaps, dwFXAlphaCaps, dwPalCaps, … dwVidMemTotal (60), dwVidMemFree (64)
        foreach (uint caps in new[] { driverCaps, helCaps })
        {
            if (caps == 0)
            {
                continue;
            }

            uint size = Math.Clamp(M.Read32(caps), 4u, 380u);
            M.Fill(caps + 4, 0, size - 4);
            M.Write32(caps + 4, 0x40 | 0x200 | 0x400000 | 0x4000000 | 0x8000000); // BLT, BLTSTRETCH, COLORKEY, BLTCOLORFILL, PALETTE
            M.Write32(caps + 12, 0x200 | 0x2);                                     // CKEY_SRCBLT, CKEY_DESTBLT
            M.Write32(caps + 24, DDPCAPS_8BIT | DDPCAPS_PRIMARYSURFACE);
            if (size >= 68)
            {
                M.Write32(caps + 60, 256u << 20);
                M.Write32(caps + 64, 200u << 20);
            }
        }

        return DD_OK;
    }

    /// <summary>Returns the name of the display driver.</summary>
    [ComMethod("IDirectDraw4", "GetDeviceIdentifier")]
    [ComMethod("IDirectDraw7", "GetDeviceIdentifier")]
    public static uint IDirectDraw_GetDeviceIdentifier(uint self, uint id, uint flags)
    {
        // DDDEVICEIDENTIFIER(2): szDriver[512], szDescription[512], liDriverVersion, dwVendorId, dwDeviceId, dwSubSysId, dwRevision, guidDeviceIdentifier [, dwWHQLLevel]
        M.Fill(id, 0, VersionOf(self) == 7 ? 1072u : 1068u);
        E.WriteAnsiString(id, "sharp86.drv");
        E.WriteAnsiString(id + 512, "Sharp86 Display Adapter");
        M.Write64(id + 1024, 0x0006000E00000001);
        ComRegistry.WriteGuid(id + 1048, DeviceGuid);
        return DD_OK;
    }

    /// <summary>Returns the current display mode.</summary>
    [ComMethod("IDirectDraw", "GetDisplayMode")]
    [ComMethod("IDirectDraw2", "GetDisplayMode")]
    [ComMethod("IDirectDraw4", "GetDisplayMode")]
    [ComMethod("IDirectDraw7", "GetDisplayMode")]
    public static uint IDirectDraw_GetDisplayMode(uint self, uint desc)
    {
        if (desc == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        WriteModeDesc(desc, M.Read32(desc) >= 124, User32.ScreenWidth, User32.ScreenHeight, User32.ScreenBpp);
        return DD_OK;
    }

    /// <summary>Returns the supported FOURCC formats (none).</summary>
    [ComMethod("IDirectDraw", "GetFourCCCodes")]
    [ComMethod("IDirectDraw2", "GetFourCCCodes")]
    [ComMethod("IDirectDraw4", "GetFourCCCodes")]
    [ComMethod("IDirectDraw7", "GetFourCCCodes")]
    public static uint IDirectDraw_GetFourCCCodes(uint self, uint pCount, uint codes)
    {
        if (pCount != 0)
        {
            M.Write32(pCount, 0);
        }

        return DD_OK;
    }

    /// <summary>Returns the surface GDI draws on (the primary surface).</summary>
    [ComMethod("IDirectDraw", "GetGDISurface")]
    [ComMethod("IDirectDraw2", "GetGDISurface")]
    [ComMethod("IDirectDraw4", "GetGDISurface")]
    [ComMethod("IDirectDraw7", "GetGDISurface")]
    public static uint IDirectDraw_GetGDISurface(uint self, uint ppSurface)
    {
        var dd = Draw(self);
        if (ppSurface == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        if (dd?.Primary == null)
        {
            M.Write32(ppSurface, 0);
            return DDERR_NOTFOUND;
        }

        M.Write32(ppSurface, Expose(dd.Primary, VersionOf(self) >= 4 ? VersionOf(self) : 1));
        return DD_OK;
    }

    /// <summary>Returns the refresh rate (60 Hz).</summary>
    [ComMethod("IDirectDraw", "GetMonitorFrequency")]
    [ComMethod("IDirectDraw2", "GetMonitorFrequency")]
    [ComMethod("IDirectDraw4", "GetMonitorFrequency")]
    [ComMethod("IDirectDraw7", "GetMonitorFrequency")]
    public static uint IDirectDraw_GetMonitorFrequency(uint self, uint pFreq)
    {
        if (pFreq != 0)
        {
            M.Write32(pFreq, 60);
        }

        return DD_OK;
    }

    /// <summary>Returns the scan line being drawn (derived from the time).</summary>
    [ComMethod("IDirectDraw", "GetScanLine")]
    [ComMethod("IDirectDraw2", "GetScanLine")]
    [ComMethod("IDirectDraw4", "GetScanLine")]
    [ComMethod("IDirectDraw7", "GetScanLine")]
    public static uint IDirectDraw_GetScanLine(uint self, uint pLine)
    {
        if (pLine != 0)
        {
            M.Write32(pLine, (uint)((Environment.TickCount64 % 17) * User32.ScreenHeight / 17));
        }

        return DD_OK;
    }

    /// <summary>Returns the surface of a DC (only DCs from GetDC of a surface; not tracked).</summary>
    [ComMethod("IDirectDraw4", "GetSurfaceFromDC")]
    [ComMethod("IDirectDraw7", "GetSurfaceFromDC")]
    public static uint IDirectDraw_GetSurfaceFromDC(uint self, uint hdc, uint ppSurface)
    {
        if (ppSurface != 0)
        {
            M.Write32(ppSurface, 0);
        }

        return DDERR_NOTFOUND;
    }

    /// <summary>Reports whether the display is in the vertical blank.</summary>
    [ComMethod("IDirectDraw", "GetVerticalBlankStatus")]
    [ComMethod("IDirectDraw2", "GetVerticalBlankStatus")]
    [ComMethod("IDirectDraw4", "GetVerticalBlankStatus")]
    [ComMethod("IDirectDraw7", "GetVerticalBlankStatus")]
    public static uint IDirectDraw_GetVerticalBlankStatus(uint self, uint pIsInVB)
    {
        if (pIsInVB != 0)
        {
            M.Write32(pIsInVB, Environment.TickCount64 % 17 == 0 ? 1u : 0u);
        }

        return DD_OK;
    }

    /// <summary>Initializes a DirectDraw object created with CoCreateInstance (already initialized).</summary>
    [ComMethod("IDirectDraw", "Initialize")]
    [ComMethod("IDirectDraw2", "Initialize")]
    [ComMethod("IDirectDraw4", "Initialize")]
    [ComMethod("IDirectDraw7", "Initialize")]
    public static uint IDirectDraw_Initialize(uint self, uint guid) => DDERR_ALREADYINITIALIZED;

    /// <summary>Restores lost surfaces (surfaces are never lost).</summary>
    [ComMethod("IDirectDraw4", "RestoreAllSurfaces")]
    [ComMethod("IDirectDraw7", "RestoreAllSurfaces")]
    public static uint IDirectDraw_RestoreAllSurfaces(uint self) => DD_OK;

    /// <summary>Restores the desktop display mode.</summary>
    [ComMethod("IDirectDraw", "RestoreDisplayMode")]
    [ComMethod("IDirectDraw2", "RestoreDisplayMode")]
    [ComMethod("IDirectDraw4", "RestoreDisplayMode")]
    [ComMethod("IDirectDraw7", "RestoreDisplayMode")]
    public static uint IDirectDraw_RestoreDisplayMode(uint self)
    {
        var dd = Draw(self);
        if (dd != null && dd.ModeChanged)
        {
            User32.SetScreenMode(1920, 1080, 32);
            dd.ModeChanged = false;
        }

        return DD_OK;
    }

    /// <summary>Sets normal (windowed) or exclusive fullscreen mode for a window.</summary>
    [ComMethod("IDirectDraw", "SetCooperativeLevel")]
    [ComMethod("IDirectDraw2", "SetCooperativeLevel")]
    [ComMethod("IDirectDraw4", "SetCooperativeLevel")]
    [ComMethod("IDirectDraw7", "SetCooperativeLevel")]
    public static uint IDirectDraw_SetCooperativeLevel(uint self, uint hwnd, uint flags)
    {
        var dd = Draw(self);
        if (dd == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        if ((flags & DDSCL_EXCLUSIVE) != 0 && (flags & DDSCL_FULLSCREEN) == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        if (User32.Win(dd.CoopHwnd) is { } old)
        {
            old.ExclusiveFullscreen = false;
        }

        dd.CoopHwnd = hwnd;
        if (User32.Win(hwnd) is { } cw)
        {
            cw.ExclusiveFullscreen = (flags & DDSCL_EXCLUSIVE) != 0;
        }

        dd.CoopFlags = flags;
        Trace($"SetCooperativeLevel(0x{hwnd:X}, {((flags & DDSCL_EXCLUSIVE) != 0 ? "exclusive fullscreen" : "normal")})");
        if ((flags & DDSCL_FULLSCREEN) != 0 && User32.Win(hwnd) is { } w && !w.IsChildWindow)
        {
            User32.SetWindowPosCore(w, User32.HWND_TOP, 0, 0, User32.ScreenWidth, User32.ScreenHeight, User32.SWP_NOACTIVATE);
        }

        return DD_OK;
    }

    /// <summary>Changes the display mode (IDirectDraw version: width, height, bits per pixel).</summary>
    [ComMethod("IDirectDraw", "SetDisplayMode")]
    public static uint IDirectDraw_SetDisplayMode(uint self, uint width, uint height, uint bpp)
    {
        var dd = Draw(self);
        if (dd == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        if (!User32.IsSupportedMode((int)width, (int)height, (int)bpp))
        {
            return DDERR_INVALIDMODE;
        }

        User32.SetScreenMode((int)width, (int)height, (int)bpp);
        dd.ModeChanged = true;
        Trace($"SetDisplayMode({width}x{height}x{bpp})");
        if (dd.Exclusive && User32.Win(dd.CoopHwnd) is { } w && !w.IsChildWindow)
        {
            User32.SetWindowPosCore(w, User32.HWND_TOP, 0, 0, (int)width, (int)height, User32.SWP_NOACTIVATE);
        }

        return DD_OK;
    }

    /// <summary>Starts a display mode test (not supported).</summary>
    [ComMethod("IDirectDraw7", "StartModeTest")]
    public static uint IDirectDraw_StartModeTest(uint self, uint modes, uint count, uint flags) => DDERR_UNSUPPORTED;

    /// <summary>Checks whether the cooperative level allows drawing (always).</summary>
    [ComMethod("IDirectDraw4", "TestCooperativeLevel")]
    [ComMethod("IDirectDraw7", "TestCooperativeLevel")]
    public static uint IDirectDraw_TestCooperativeLevel(uint self) => DD_OK;

    /// <summary>Waits for the next vertical blank (60 Hz).</summary>
    [ComMethod("IDirectDraw", "WaitForVerticalBlank")]
    [ComMethod("IDirectDraw2", "WaitForVerticalBlank")]
    [ComMethod("IDirectDraw4", "WaitForVerticalBlank")]
    [ComMethod("IDirectDraw7", "WaitForVerticalBlank")]
    public static uint IDirectDraw_WaitForVerticalBlank(uint self, uint flags, uint hEvent)
    {
        WaitVBlank();
        return DD_OK;
    }
}
