using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>
/// ddraw.dll (DirectDraw 1-7: surfaces, blits, palettes): constants, COM interface definitions and exported functions.
/// Surfaces live in guest memory; blits, colour fills and colour keys run in .NET. The primary surface is
/// "the screen": it is converted into the cooperative window's off-screen bitmap (when a screenshot is taken),
/// so --screenshot shows what the program drew.
/// </summary>
[Dll(Dll)]
public static partial class Ddraw
{
    public const string Dll = "ddraw.dll";

    // ------------------------------------------------------------------ constants

    public const uint DD_OK = 0;
    public const uint DDERR_GENERIC = 0x80004005;
    public const uint DDERR_UNSUPPORTED = 0x80004001;
    public const uint DDERR_INVALIDPARAMS = 0x80070057;
    public const uint DDERR_OUTOFMEMORY = 0x8007000E;
    public const uint DDERR_NOAGGREGATION = 0x80040110;
    public const uint DDERR_INVALIDOBJECT = 0x88760082;
    public const uint DDERR_INVALIDMODE = 0x88760078;
    public const uint DDERR_INVALIDRECT = 0x88760096;
    public const uint DDERR_NOTFOUND = 0x887600FF;
    public const uint DDERR_NOPALETTEATTACHED = 0x88760230;
    public const uint DDERR_NOCLIPPERATTACHED = 0x887600CE;
    public const uint DDERR_NOCOLORKEY = 0x887600D7;
    public const uint DDERR_NOTLOCKED = 0x88760248;
    public const uint DDERR_ALREADYINITIALIZED = 0x887600A5;
    public const uint DDERR_NOTFLIPPABLE = 0x887601B6;
    public const uint DDERR_NOCLIPLIST = 0x887600CD;
    public const uint DDERR_INVALIDPIXELFORMAT = 0x88760091;
    public const uint DDERR_INVALIDCAPS = 0x88760064;
    public const uint DDERR_NOTPALETTIZED = 0x88760244;
    public const uint DDERR_CANTCREATEDC = 0x8876024D;
    public const uint DDERR_DCALREADYCREATED = 0x8876026C;
    public const uint DDERR_NODC = 0x8876024F;
    public const uint DDERR_NOEXCLUSIVEMODE = 0x887600E1;

    public const uint DDSD_CAPS = 0x1;
    public const uint DDSD_HEIGHT = 0x2;
    public const uint DDSD_WIDTH = 0x4;
    public const uint DDSD_PITCH = 0x8;
    public const uint DDSD_BACKBUFFERCOUNT = 0x20;
    public const uint DDSD_LPSURFACE = 0x800;
    public const uint DDSD_PIXELFORMAT = 0x1000;
    public const uint DDSD_CKDESTBLT = 0x4000;
    public const uint DDSD_CKSRCBLT = 0x10000;
    public const uint DDSD_REFRESHRATE = 0x40000;
    public const uint DDSCAPS_BACKBUFFER = 0x4;
    public const uint DDSCAPS_COMPLEX = 0x8;
    public const uint DDSCAPS_FLIP = 0x10;
    public const uint DDSCAPS_FRONTBUFFER = 0x20;
    public const uint DDSCAPS_OFFSCREENPLAIN = 0x40;
    public const uint DDSCAPS_PALETTE = 0x100;
    public const uint DDSCAPS_PRIMARYSURFACE = 0x200;
    public const uint DDSCAPS_SYSTEMMEMORY = 0x800;
    public const uint DDSCAPS_TEXTURE = 0x1000;
    public const uint DDSCAPS_3DDEVICE = 0x2000;
    public const uint DDSCAPS_VIDEOMEMORY = 0x4000;
    public const uint DDSCAPS_VISIBLE = 0x8000;
    public const uint DDSCAPS_ZBUFFER = 0x20000;
    public const uint DDSCAPS_OWNDC = 0x40000;
    public const uint DDSCAPS_LOCALVIDMEM = 0x10000000;
    public const uint DDPF_ALPHAPIXELS = 0x1;
    public const uint DDPF_FOURCC = 0x4;
    public const uint DDPF_PALETTEINDEXED8 = 0x20;
    public const uint DDPF_RGB = 0x40;
    public const uint DDPF_ZBUFFER = 0x400;
    public const uint DDSCL_FULLSCREEN = 0x1;
    public const uint DDSCL_NORMAL = 0x8;
    public const uint DDSCL_EXCLUSIVE = 0x10;
    public const uint DDBLT_COLORFILL = 0x400;
    public const uint DDBLT_DDFX = 0x800;
    public const uint DDBLT_KEYDEST = 0x2000;
    public const uint DDBLT_KEYSRC = 0x8000;
    public const uint DDBLT_KEYSRCOVERRIDE = 0x10000;
    public const uint DDBLT_KEYDESTOVERRIDE = 0x4000;
    public const uint DDBLT_ROP = 0x20000;
    public const uint DDBLTFAST_SRCCOLORKEY = 0x1;
    public const uint DDBLTFAST_DESTCOLORKEY = 0x2;
    public const uint DDCKEY_DESTBLT = 0x2;
    public const uint DDCKEY_SRCBLT = 0x8;
    public const uint DDCKEY_COLORSPACE = 0x1;
    public const uint DDFLIP_NOVSYNC = 0x8;
    public const uint DDPCAPS_4BIT = 0x1;
    public const uint DDPCAPS_8BIT = 0x4;
    public const uint DDPCAPS_PRIMARYSURFACE = 0x10;
    public const uint DDPCAPS_ALLOW256 = 0x40;
    public const uint DDEDM_REFRESHRATES = 0x1;

    // ------------------------------------------------------------------ interfaces

    private static readonly string[] DirectDrawV1 = [
        "QueryInterface", "AddRef", "Release", "Compact", "CreateClipper", "CreatePalette",
        "CreateSurface", "DuplicateSurface", "EnumDisplayModes", "EnumSurfaces", "FlipToGDISurface", "GetCaps", "GetDisplayMode",
        "GetFourCCCodes", "GetGDISurface", "GetMonitorFrequency", "GetScanLine", "GetVerticalBlankStatus", "Initialize",
        "RestoreDisplayMode", "SetCooperativeLevel", "SetDisplayMode", "WaitForVerticalBlank",
    ];

    private static readonly string[] DirectDrawV2 = [.. DirectDrawV1, "GetAvailableVidMem"];
    private static readonly string[] DirectDrawV4 = [.. DirectDrawV2, "GetSurfaceFromDC", "RestoreAllSurfaces", "TestCooperativeLevel", "GetDeviceIdentifier"];
    private static readonly string[] DirectDrawV7 = [.. DirectDrawV4, "StartModeTest", "EvaluateMode"];

    private static readonly string[] SurfaceV1 = [
        "QueryInterface", "AddRef", "Release", "AddAttachedSurface", "AddOverlayDirtyRect", "Blt",
        "BltBatch", "BltFast", "DeleteAttachedSurface", "EnumAttachedSurfaces", "EnumOverlayZOrders", "Flip", "GetAttachedSurface",
        "GetBltStatus", "GetCaps", "GetClipper", "GetColorKey", "GetDC", "GetFlipStatus", "GetOverlayPosition", "GetPalette",
        "GetPixelFormat", "GetSurfaceDesc", "Initialize", "IsLost", "Lock", "ReleaseDC", "Restore", "SetClipper", "SetColorKey",
        "SetOverlayPosition", "SetPalette", "Unlock", "UpdateOverlay", "UpdateOverlayDisplay", "UpdateOverlayZOrder",
    ];

    private static readonly string[] SurfaceV2 = [.. SurfaceV1, "GetDDInterface", "PageLock", "PageUnlock"];
    private static readonly string[] SurfaceV3 = [.. SurfaceV2, "SetSurfaceDesc"];
    private static readonly string[] SurfaceV4 = [.. SurfaceV3, "SetPrivateData", "GetPrivateData", "FreePrivateData", "GetUniquenessValue", "ChangeUniquenessValue"];
    private static readonly string[] SurfaceV7 = [.. SurfaceV4, "SetPriority", "GetPriority", "SetLOD", "GetLOD"];

    public static readonly ComInterface IDirectDraw = new("IDirectDraw", Dll, new("6C14DB80-A733-11CE-A521-0020AF0BE560"), DirectDrawV1);
    public static readonly ComInterface IDirectDraw2 = new("IDirectDraw2", Dll, new("B3A6F3E0-2B43-11CF-A2DE-00AA00B93356"), DirectDrawV2);
    public static readonly ComInterface IDirectDraw4 = new("IDirectDraw4", Dll, new("9C59509A-39BD-11D1-8C4A-00C04FD930C5"), DirectDrawV4);
    public static readonly ComInterface IDirectDraw7 = new("IDirectDraw7", Dll, new("15E65EC0-3B9C-11D2-B92F-00609797EA5B"), DirectDrawV7);
    public static readonly ComInterface IDirectDrawSurface = new("IDirectDrawSurface", Dll, new("6C14DB81-A733-11CE-A521-0020AF0BE560"), SurfaceV1);
    public static readonly ComInterface IDirectDrawSurface2 = new("IDirectDrawSurface2", Dll, new("57805885-6EEC-11CF-9441-A82303C10E27"), SurfaceV2);
    public static readonly ComInterface IDirectDrawSurface3 = new("IDirectDrawSurface3", Dll, new("DA044E00-69B2-11D0-A1D5-00AA00B8DFBB"), SurfaceV3);
    public static readonly ComInterface IDirectDrawSurface4 = new("IDirectDrawSurface4", Dll, new("0B2B8630-AD35-11D0-8EA6-00609797EA5B"), SurfaceV4);
    public static readonly ComInterface IDirectDrawSurface7 = new("IDirectDrawSurface7", Dll, new("06675A80-3B9B-11D2-B92F-00609797EA5B"), SurfaceV7);
    public static readonly ComInterface IDirectDrawPalette = new(
        "IDirectDrawPalette",
        Dll,
        new("6C14DB84-A733-11CE-A521-0020AF0BE560"),
        ["QueryInterface", "AddRef", "Release", "GetCaps", "GetEntries", "Initialize", "SetEntries"]);

    public static readonly ComInterface IDirectDrawClipper = new(
        "IDirectDrawClipper",
        Dll,
        new("6C14DB85-A733-11CE-A521-0020AF0BE560"),
        ["QueryInterface", "AddRef", "Release", "GetClipList", "GetHWnd", "Initialize", "IsClipListChanged", "SetClipList", "SetHWnd"]);

    private static readonly ComInterface[] DrawInterfaces = [IDirectDraw, IDirectDraw2, IDirectDraw4, IDirectDraw7];
    private static readonly ComInterface[] SurfaceInterfaces = [IDirectDrawSurface, IDirectDrawSurface2, IDirectDrawSurface3, IDirectDrawSurface4, IDirectDrawSurface7];

    /// <summary>GUID reported for the (single) display device.</summary>
    public static readonly Guid DeviceGuid = new("5348ac86-0001-4d44-8a00-536861727038");

    public static void DefineInterfaces()
    {
        foreach (var i in DrawInterfaces.Concat(SurfaceInterfaces))
        {
            E.Com.Define(i);
        }

        E.Com.Define(IDirectDrawPalette);
        E.Com.Define(IDirectDrawClipper);
    }

    public static void Trace(string message)
    {
        if (E.Options.Trace)
        {
            E.Log("[ddraw] " + message);
        }
    }

    // ------------------------------------------------------------------ creation

    public static uint CreateDirectDraw(uint guid, uint ppDD, uint outer, string iface)
    {
        if (ppDD == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        M.Write32(ppDD, 0);
        if (outer != 0)
        {
            return DDERR_NOAGGREGATION;
        }

        if (guid > 2)
        {
            // DDCREATE_HARDWAREONLY = 2, DDCREATE_EMULATIONONLY = 1; otherwise a device GUID
            var g = ComRegistry.ReadGuid(guid);
            if (g != Guid.Empty && g != DeviceGuid)
            {
                return DDERR_INVALIDPARAMS;
            }
        }

        DefineInterfaces();
        var dd = new DirectDraw();
        Current = dd;
        M.Write32(ppDD, E.Com.Expose(dd, iface));
        Trace($"{iface} created");
        return DD_OK;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Creates a DirectDraw object (IDirectDraw).</summary>
    [Export]
    public static uint DirectDrawCreate(uint guid, uint ppDD, uint outer) => CreateDirectDraw(guid, ppDD, outer, "IDirectDraw");

    /// <summary>Creates a clipper that is not bound to a DirectDraw object.</summary>
    [Export]
    public static uint DirectDrawCreateClipper(uint flags, uint ppClipper, uint outer)
    {
        if (ppClipper == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        DefineInterfaces();
        M.Write32(ppClipper, E.Com.Expose(new Clipper(), "IDirectDrawClipper"));
        return DD_OK;
    }

    /// <summary>Creates a DirectDraw 7 object (IDirectDraw7).</summary>
    [Export]
    public static uint DirectDrawCreateEx(uint guid, uint ppDD, uint iid, uint outer)
    {
        if (iid == 0 || ComRegistry.ReadGuid(iid) != IDirectDraw7.Iid)
        {
            return DDERR_INVALIDPARAMS;
        }

        return CreateDirectDraw(guid, ppDD, outer, "IDirectDraw7");
    }

    /// <summary>Enumerates the DirectDraw devices: the primary display driver (GUID NULL).</summary>
    [Export]
    public static uint DirectDrawEnumerateA(uint callback, uint context)
    {
        if (callback == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        uint desc = User32.AllocText("Primary Display Driver", false);
        uint name = User32.AllocText("display", false);
        try
        {
            E.CallGuest(callback, 0, desc, name, context);
        }
        finally
        {
            E.ProcessHeap.Free(desc);
            E.ProcessHeap.Free(name);
        }

        return DD_OK;
    }

    /// <summary>Enumerates the DirectDraw devices: the primary display driver (GUID NULL).</summary>
    [Export]
    public static uint DirectDrawEnumerateExA(uint callback, uint context, uint flags)
    {
        if (callback == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        uint desc = User32.AllocText("Primary Display Driver", false);
        uint name = User32.AllocText("display", false);
        try
        {
            E.CallGuest(callback, 0, desc, name, context, 0);
        }
        finally
        {
            E.ProcessHeap.Free(desc);
            E.ProcessHeap.Free(name);
        }

        return DD_OK;
    }

    /// <summary>Enumerates the DirectDraw devices: the primary display driver (GUID NULL).</summary>
    [Export]
    public static uint DirectDrawEnumerateExW(uint callback, uint context, uint flags)
    {
        if (callback == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        uint desc = E.AllocUtf16("Primary Display Driver");
        uint name = E.AllocUtf16("display");
        try
        {
            E.CallGuest(callback, 0, desc, name, context, 0);
        }
        finally
        {
            E.ProcessHeap.Free(desc);
            E.ProcessHeap.Free(name);
        }

        return DD_OK;
    }

    /// <summary>Enumerates the DirectDraw devices: the primary display driver (GUID NULL).</summary>
    [Export]
    public static uint DirectDrawEnumerateW(uint callback, uint context)
    {
        if (callback == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        uint desc = E.AllocUtf16("Primary Display Driver");
        uint name = E.AllocUtf16("display");
        try
        {
            E.CallGuest(callback, 0, desc, name, context);
        }
        finally
        {
            E.ProcessHeap.Free(desc);
            E.ProcessHeap.Free(name);
        }

        return DD_OK;
    }

    /// <summary>Reports whether the DLL can be unloaded (S_FALSE).</summary>
    [Export]
    public static uint DllCanUnloadNow() => 1;

    /// <summary>Sets DirectDraw compatibility flags (accepted).</summary>
    [Export]
    public static uint SetAppCompatData(uint type, uint value) => DD_OK;
}
