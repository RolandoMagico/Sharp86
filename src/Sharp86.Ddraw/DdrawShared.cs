using Sharp86.Runtime;
using static Sharp86.Api.W;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>
/// DirectDraw (interfaces of versions 1, 2, 4 and 7): the DirectDraw object, surfaces in guest memory, palettes
/// and clippers. Blits, colour fills and colour keys run in .NET. The primary surface is "the screen": it is
/// converted into the cooperative window's off-screen bitmap (when a screenshot is taken), so --screenshot shows
/// what the program drew.
/// </summary>
public static class DdrawShared
{
    public const string Dll = "ddraw.dll";

    // ------------------------------------------------------------------ constants

    public const uint DD_OK = 0, DDERR_GENERIC = 0x80004005, DDERR_UNSUPPORTED = 0x80004001, DDERR_INVALIDPARAMS = 0x80070057,
        DDERR_OUTOFMEMORY = 0x8007000E, DDERR_NOAGGREGATION = 0x80040110, DDERR_INVALIDOBJECT = 0x88760082,
        DDERR_INVALIDMODE = 0x88760078, DDERR_INVALIDRECT = 0x88760096, DDERR_NOTFOUND = 0x887600FF,
        DDERR_NOPALETTEATTACHED = 0x88760230, DDERR_NOCLIPPERATTACHED = 0x887600CE, DDERR_NOCOLORKEY = 0x887600D7,
        DDERR_NOTLOCKED = 0x88760248, DDERR_ALREADYINITIALIZED = 0x887600A5, DDERR_NOTFLIPPABLE = 0x887601B6,
        DDERR_NOCLIPLIST = 0x887600CD, DDERR_INVALIDPIXELFORMAT = 0x88760091, DDERR_INVALIDCAPS = 0x88760064,
        DDERR_NOTPALETTIZED = 0x88760244, DDERR_CANTCREATEDC = 0x8876024D, DDERR_DCALREADYCREATED = 0x8876026C,
        DDERR_NODC = 0x8876024F, DDERR_NOEXCLUSIVEMODE = 0x887600E1;

    public const uint DDSD_CAPS = 0x1, DDSD_HEIGHT = 0x2, DDSD_WIDTH = 0x4, DDSD_PITCH = 0x8, DDSD_BACKBUFFERCOUNT = 0x20,
        DDSD_LPSURFACE = 0x800, DDSD_PIXELFORMAT = 0x1000, DDSD_CKDESTBLT = 0x4000, DDSD_CKSRCBLT = 0x10000,
        DDSD_REFRESHRATE = 0x40000;
    public const uint DDSCAPS_BACKBUFFER = 0x4, DDSCAPS_COMPLEX = 0x8, DDSCAPS_FLIP = 0x10, DDSCAPS_FRONTBUFFER = 0x20,
        DDSCAPS_OFFSCREENPLAIN = 0x40, DDSCAPS_PALETTE = 0x100, DDSCAPS_PRIMARYSURFACE = 0x200, DDSCAPS_SYSTEMMEMORY = 0x800,
        DDSCAPS_TEXTURE = 0x1000, DDSCAPS_3DDEVICE = 0x2000, DDSCAPS_VIDEOMEMORY = 0x4000, DDSCAPS_VISIBLE = 0x8000,
        DDSCAPS_ZBUFFER = 0x20000, DDSCAPS_OWNDC = 0x40000, DDSCAPS_LOCALVIDMEM = 0x10000000;
    public const uint DDPF_ALPHAPIXELS = 0x1, DDPF_FOURCC = 0x4, DDPF_PALETTEINDEXED8 = 0x20, DDPF_RGB = 0x40, DDPF_ZBUFFER = 0x400;
    public const uint DDSCL_FULLSCREEN = 0x1, DDSCL_NORMAL = 0x8, DDSCL_EXCLUSIVE = 0x10;
    public const uint DDBLT_COLORFILL = 0x400, DDBLT_DDFX = 0x800, DDBLT_KEYDEST = 0x2000, DDBLT_KEYSRC = 0x8000,
        DDBLT_KEYSRCOVERRIDE = 0x10000, DDBLT_KEYDESTOVERRIDE = 0x4000, DDBLT_ROP = 0x20000;
    public const uint DDBLTFAST_SRCCOLORKEY = 0x1, DDBLTFAST_DESTCOLORKEY = 0x2;
    public const uint DDCKEY_DESTBLT = 0x2, DDCKEY_SRCBLT = 0x8, DDCKEY_COLORSPACE = 0x1;
    public const uint DDFLIP_NOVSYNC = 0x8;
    public const uint DDPCAPS_4BIT = 0x1, DDPCAPS_8BIT = 0x4, DDPCAPS_PRIMARYSURFACE = 0x10, DDPCAPS_ALLOW256 = 0x40;
    public const uint DDEDM_REFRESHRATES = 0x1;

    // ------------------------------------------------------------------ interfaces

    static readonly string[] DirectDrawV1 = ["QueryInterface", "AddRef", "Release", "Compact", "CreateClipper", "CreatePalette",
        "CreateSurface", "DuplicateSurface", "EnumDisplayModes", "EnumSurfaces", "FlipToGDISurface", "GetCaps", "GetDisplayMode",
        "GetFourCCCodes", "GetGDISurface", "GetMonitorFrequency", "GetScanLine", "GetVerticalBlankStatus", "Initialize",
        "RestoreDisplayMode", "SetCooperativeLevel", "SetDisplayMode", "WaitForVerticalBlank"];
    static readonly string[] DirectDrawV2 = [.. DirectDrawV1, "GetAvailableVidMem"];
    static readonly string[] DirectDrawV4 = [.. DirectDrawV2, "GetSurfaceFromDC", "RestoreAllSurfaces", "TestCooperativeLevel", "GetDeviceIdentifier"];
    static readonly string[] DirectDrawV7 = [.. DirectDrawV4, "StartModeTest", "EvaluateMode"];

    static readonly string[] SurfaceV1 = ["QueryInterface", "AddRef", "Release", "AddAttachedSurface", "AddOverlayDirtyRect", "Blt",
        "BltBatch", "BltFast", "DeleteAttachedSurface", "EnumAttachedSurfaces", "EnumOverlayZOrders", "Flip", "GetAttachedSurface",
        "GetBltStatus", "GetCaps", "GetClipper", "GetColorKey", "GetDC", "GetFlipStatus", "GetOverlayPosition", "GetPalette",
        "GetPixelFormat", "GetSurfaceDesc", "Initialize", "IsLost", "Lock", "ReleaseDC", "Restore", "SetClipper", "SetColorKey",
        "SetOverlayPosition", "SetPalette", "Unlock", "UpdateOverlay", "UpdateOverlayDisplay", "UpdateOverlayZOrder"];
    static readonly string[] SurfaceV2 = [.. SurfaceV1, "GetDDInterface", "PageLock", "PageUnlock"];
    static readonly string[] SurfaceV3 = [.. SurfaceV2, "SetSurfaceDesc"];
    static readonly string[] SurfaceV4 = [.. SurfaceV3, "SetPrivateData", "GetPrivateData", "FreePrivateData", "GetUniquenessValue", "ChangeUniquenessValue"];
    static readonly string[] SurfaceV7 = [.. SurfaceV4, "SetPriority", "GetPriority", "SetLOD", "GetLOD"];

    public static readonly ComInterface IDirectDraw = new("IDirectDraw", Dll, new("6C14DB80-A733-11CE-A521-0020AF0BE560"), DirectDrawV1);
    public static readonly ComInterface IDirectDraw2 = new("IDirectDraw2", Dll, new("B3A6F3E0-2B43-11CF-A2DE-00AA00B93356"), DirectDrawV2);
    public static readonly ComInterface IDirectDraw4 = new("IDirectDraw4", Dll, new("9C59509A-39BD-11D1-8C4A-00C04FD930C5"), DirectDrawV4);
    public static readonly ComInterface IDirectDraw7 = new("IDirectDraw7", Dll, new("15E65EC0-3B9C-11D2-B92F-00609797EA5B"), DirectDrawV7);
    public static readonly ComInterface IDirectDrawSurface = new("IDirectDrawSurface", Dll, new("6C14DB81-A733-11CE-A521-0020AF0BE560"), SurfaceV1);
    public static readonly ComInterface IDirectDrawSurface2 = new("IDirectDrawSurface2", Dll, new("57805885-6EEC-11CF-9441-A82303C10E27"), SurfaceV2);
    public static readonly ComInterface IDirectDrawSurface3 = new("IDirectDrawSurface3", Dll, new("DA044E00-69B2-11D0-A1D5-00AA00B8DFBB"), SurfaceV3);
    public static readonly ComInterface IDirectDrawSurface4 = new("IDirectDrawSurface4", Dll, new("0B2B8630-AD35-11D0-8EA6-00609797EA5B"), SurfaceV4);
    public static readonly ComInterface IDirectDrawSurface7 = new("IDirectDrawSurface7", Dll, new("06675A80-3B9B-11D2-B92F-00609797EA5B"), SurfaceV7);
    public static readonly ComInterface IDirectDrawPalette = new("IDirectDrawPalette", Dll, new("6C14DB84-A733-11CE-A521-0020AF0BE560"),
        ["QueryInterface", "AddRef", "Release", "GetCaps", "GetEntries", "Initialize", "SetEntries"]);
    public static readonly ComInterface IDirectDrawClipper = new("IDirectDrawClipper", Dll, new("6C14DB85-A733-11CE-A521-0020AF0BE560"),
        ["QueryInterface", "AddRef", "Release", "GetClipList", "GetHWnd", "Initialize", "IsClipListChanged", "SetClipList", "SetHWnd"]);

    static readonly ComInterface[] DrawInterfaces = [IDirectDraw, IDirectDraw2, IDirectDraw4, IDirectDraw7];
    static readonly ComInterface[] SurfaceInterfaces = [IDirectDrawSurface, IDirectDrawSurface2, IDirectDrawSurface3, IDirectDrawSurface4, IDirectDrawSurface7];

    public static void DefineInterfaces()
    {
        foreach (var i in DrawInterfaces.Concat(SurfaceInterfaces)) E.Com.Define(i);
        E.Com.Define(IDirectDrawPalette);
        E.Com.Define(IDirectDrawClipper);
    }

    public static void Trace(string message) { if (E.Options.Trace) E.Log("[ddraw] " + message); }

    // ------------------------------------------------------------------ objects

    public sealed class DirectDraw : ComObject
    {
        public uint CoopHwnd, CoopFlags;
        public Surface? Primary;
        public bool ModeChanged;
        public bool Exclusive => (CoopFlags & DDSCL_EXCLUSIVE) != 0;

        public override string? InterfaceFor(Guid iid) => DrawInterfaces.FirstOrDefault(i => i.Iid == iid)?.Name;

        public override void OnFinalRelease()
        {
            if (ModeChanged) U32.SetScreenMode(1920, 1080, 32);
            if (Current == this) Current = null;
            Trace("DirectDraw object released");
        }
    }

    public sealed class Surface : ComObject
    {
        public required DirectDraw Owner;
        public int Width, Height, Bpp, Pitch;
        public uint Memory, Caps, PfFlags, MaskR, MaskG, MaskB, MaskA;
        public bool OwnsMemory = true;
        public Surface? Next;         // flipping chain: front -> back -> … (GetAttachedSurface(BACKBUFFER))
        public Surface? ChainFront;   // the front buffer of the chain this surface belongs to
        public readonly List<Surface> Attached = [];
        public Palette? Palette;
        public Clipper? Clipper;
        public uint SrcKeyLow, SrcKeyHigh, DestKeyLow, DestKeyHigh;
        public bool HasSrcKey, HasDestKey;
        public int LockCount;
        public uint Dc;
        public uint Uniqueness = 1;
        public bool IsPrimary => (Caps & DDSCAPS_PRIMARYSURFACE) != 0;
        public bool IsVisible => IsPrimary || (Caps & DDSCAPS_FRONTBUFFER) != 0 && ChainFront == this;

        public override string? InterfaceFor(Guid iid) => SurfaceInterfaces.FirstOrDefault(i => i.Iid == iid)?.Name;

        public override void OnFinalRelease()
        {
            if (Owner.Primary == this) Owner.Primary = null;
            for (var s = Next; s != null && s != this; s = s.Next) s.FreeMemory();
            FreeMemory();
            Trace($"surface {Width}x{Height}x{Bpp} released");
        }

        public void FreeMemory()
        {
            if (Dc != 0) { E.Handles.Close(Dc); Dc = 0; }
            if (OwnsMemory && Memory != 0) E.Space.Release(Memory);
            Memory = 0;
        }

        public uint Address(int x, int y) => Memory + (uint)(y * Pitch + x * (Bpp / 8));
    }

    public sealed class Palette : ComObject
    {
        public uint Caps;
        public readonly uint[] Entries = new uint[256]; // PALETTEENTRY as 0xFFBBGGRR (peRed, peGreen, peBlue, peFlags)
        public override string? InterfaceFor(Guid iid) => iid == IDirectDrawPalette.Iid ? "IDirectDrawPalette" : null;
    }

    public sealed class Clipper : ComObject
    {
        public uint Hwnd;
        public G.GdiRect[]? ClipList;
        public override string? InterfaceFor(Guid iid) => iid == IDirectDrawClipper.Iid ? "IDirectDrawClipper" : null;
    }

    public static DirectDraw? Current;

    public static DirectDraw? Draw(uint self) => E.Com.Get<DirectDraw>(self);
    public static Surface? Surf(uint self) => E.Com.Get<Surface>(self);
    public static Palette? Pal(uint self) => E.Com.Get<Palette>(self);
    public static Clipper? Clip(uint self) => E.Com.Get<Clipper>(self);

    /// <summary>Interface version of a guest pointer: 1, 2, 3, 4 or 7.</summary>
    public static int VersionOf(uint self)
    {
        string? n = E.Com.InterfaceOf(self);
        if (n == null) return 1;
        char last = n[^1];
        return char.IsAsciiDigit(last) ? last - '0' : 1;
    }

    static string SurfaceInterface(int version) => version switch { 7 => "IDirectDrawSurface7", 4 => "IDirectDrawSurface4", 3 => "IDirectDrawSurface3", 2 => "IDirectDrawSurface2", _ => "IDirectDrawSurface" };

    /// <summary>The surface interface that matches a DirectDraw interface (IDirectDraw4 creates IDirectDrawSurface4, …).</summary>
    public static string SurfaceInterfaceFor(uint ddSelf) => VersionOf(ddSelf) switch { 7 => "IDirectDrawSurface7", 4 => "IDirectDrawSurface4", _ => "IDirectDrawSurface" };

    public static uint Expose(Surface s, int version)
    {
        s.RefCount++;
        return E.Com.Expose(s, SurfaceInterface(version));
    }

    // ------------------------------------------------------------------ creation

    public static uint CreateDirectDraw(uint guid, uint ppDD, uint outer, string iface)
    {
        if (ppDD == 0) return DDERR_INVALIDPARAMS;
        M.Write32(ppDD, 0);
        if (outer != 0) return DDERR_NOAGGREGATION;
        if (guid > 2) // DDCREATE_HARDWAREONLY = 2, DDCREATE_EMULATIONONLY = 1; otherwise a device GUID
        {
            var g = ComRegistry.ReadGuid(guid);
            if (g != Guid.Empty && g != DeviceGuid) return DDERR_INVALIDPARAMS;
        }
        DefineInterfaces();
        var dd = new DirectDraw();
        Current = dd;
        M.Write32(ppDD, E.Com.Expose(dd, iface));
        Trace($"{iface} created");
        return DD_OK;
    }

    /// <summary>GUID reported for the (single) display device.</summary>
    public static readonly Guid DeviceGuid = new("5348ac86-0001-4d44-8a00-536861727038");

    public static void SetPixelFormat(Surface s, int bpp)
    {
        s.Bpp = bpp;
        s.PfFlags = bpp == 8 ? DDPF_PALETTEINDEXED8 | DDPF_RGB : DDPF_RGB;
        (s.MaskR, s.MaskG, s.MaskB) = bpp switch
        {
            16 => (0xF800u, 0x07E0u, 0x001Fu),
            24 or 32 => (0xFF0000u, 0x00FF00u, 0x0000FFu),
            _ => (0u, 0u, 0u),
        };
        s.MaskA = 0;
    }

    public static bool Allocate(Surface s)
    {
        s.Pitch = (s.Width * (s.Bpp / 8) + 3) & ~3;
        uint size = (uint)Math.Max(1, s.Pitch * s.Height);
        s.Memory = E.Space.Allocate(0, size, true, 0x04);
        return s.Memory != 0;
    }

    /// <summary>IDirectDraw*::CreateSurface: primary surface (with flipping chain), off-screen surfaces, textures, z-buffers.</summary>
    public static uint CreateSurfaceCore(uint ddSelf, uint desc, uint ppSurface, uint outer)
    {
        var dd = Draw(ddSelf);
        if (dd == null || desc == 0 || ppSurface == 0) return DDERR_INVALIDPARAMS;
        M.Write32(ppSurface, 0);
        if (outer != 0) return DDERR_NOAGGREGATION;
        uint flags = M.Read32(desc + 4);
        uint caps = (flags & DDSD_CAPS) != 0 ? M.Read32(desc + 104) : 0;
        int version = VersionOf(ddSelf) is 4 or 7 ? VersionOf(ddSelf) : 1;
        bool primary = (caps & DDSCAPS_PRIMARYSURFACE) != 0;

        int width, height, bpp;
        if (primary)
        {
            width = U32.ScreenWidth; height = U32.ScreenHeight; bpp = U32.ScreenBpp;
        }
        else
        {
            if ((flags & (DDSD_WIDTH | DDSD_HEIGHT)) != (DDSD_WIDTH | DDSD_HEIGHT)) return DDERR_INVALIDPARAMS;
            width = (int)M.Read32(desc + 12); height = (int)M.Read32(desc + 8);
            bpp = U32.ScreenBpp;
            if ((flags & DDSD_PIXELFORMAT) != 0)
            {
                uint pfFlags = M.Read32(desc + 72 + 4);
                bpp = (int)M.Read32(desc + 72 + 12);
                if ((pfFlags & DDPF_PALETTEINDEXED8) != 0) bpp = 8;
                if ((pfFlags & DDPF_FOURCC) != 0) return DDERR_INVALIDPIXELFORMAT;
            }
            if (width <= 0 || height <= 0 || width > 16384 || height > 16384 || bpp is not (8 or 16 or 24 or 32)) return DDERR_INVALIDPARAMS;
        }

        var s = new Surface { Owner = dd, Width = width, Height = height, RefCount = 0 };
        SetPixelFormat(s, bpp);
        if (!primary && (flags & DDSD_PIXELFORMAT) != 0 && bpp > 8)
        {
            s.MaskR = M.Read32(desc + 72 + 16); s.MaskG = M.Read32(desc + 72 + 20); s.MaskB = M.Read32(desc + 72 + 24);
            s.MaskA = M.Read32(desc + 72 + 28);
            if (s.MaskR == 0 && s.MaskG == 0 && s.MaskB == 0) SetPixelFormat(s, bpp);
            if (s.MaskA != 0) s.PfFlags |= DDPF_ALPHAPIXELS;
        }
        s.Caps = caps | (primary ? DDSCAPS_VISIBLE | DDSCAPS_FRONTBUFFER : 0) | ((caps & DDSCAPS_SYSTEMMEMORY) == 0 ? DDSCAPS_VIDEOMEMORY | DDSCAPS_LOCALVIDMEM : 0);
        if (!primary && (caps & (DDSCAPS_TEXTURE | DDSCAPS_ZBUFFER | DDSCAPS_3DDEVICE | DDSCAPS_OFFSCREENPLAIN)) == 0) s.Caps |= DDSCAPS_OFFSCREENPLAIN;
        if (!Allocate(s)) return DDERR_OUTOFMEMORY;
        if ((flags & DDSD_CKSRCBLT) != 0) { s.HasSrcKey = true; s.SrcKeyLow = M.Read32(desc + 64); s.SrcKeyHigh = M.Read32(desc + 68); }
        if ((flags & DDSD_CKDESTBLT) != 0) { s.HasDestKey = true; s.DestKeyLow = M.Read32(desc + 48); s.DestKeyHigh = M.Read32(desc + 52); }

        if (primary)
        {
            s.ChainFront = s;
            int backs = (flags & DDSD_BACKBUFFERCOUNT) != 0 && (caps & DDSCAPS_FLIP) != 0 ? (int)M.Read32(desc + 20) : 0;
            Surface prev = s;
            for (int i = 0; i < backs; i++)
            {
                var b = new Surface { Owner = dd, Width = width, Height = height, RefCount = 1, ChainFront = s };
                SetPixelFormat(b, bpp);
                b.Caps = (caps & ~(DDSCAPS_PRIMARYSURFACE | DDSCAPS_FRONTBUFFER | DDSCAPS_VISIBLE)) | (i == 0 ? DDSCAPS_BACKBUFFER : 0) | DDSCAPS_VIDEOMEMORY | DDSCAPS_LOCALVIDMEM;
                if (!Allocate(b)) return DDERR_OUTOFMEMORY;
                prev.Next = b;
                prev = b;
            }
            if (backs > 0) prev.Next = s; // circular chain
            dd.Primary = s;
            Trace($"primary surface {width}x{height}x{bpp}, {backs} back buffer(s)");
        }
        else Trace($"surface {width}x{height}x{bpp} caps=0x{s.Caps:X} at 0x{s.Memory:X8}");
        M.Write32(ppSurface, Expose(s, version));
        return DD_OK;
    }

    // ------------------------------------------------------------------ surface descriptions

    public static void WritePixelFormat(uint pf, Surface s)
    {
        M.Fill(pf, 0, 32);
        M.Write32(pf, 32);
        M.Write32(pf + 4, s.PfFlags);
        M.Write32(pf + 12, (uint)s.Bpp);
        M.Write32(pf + 16, s.MaskR);
        M.Write32(pf + 20, s.MaskG);
        M.Write32(pf + 24, s.MaskB);
        M.Write32(pf + 28, s.MaskA);
    }

    /// <summary>Fills a DDSURFACEDESC (108 bytes) or DDSURFACEDESC2 (124 bytes, by dwSize).</summary>
    public static void WriteDesc(uint desc, Surface s, uint surfacePointer = 0)
    {
        uint size = M.Read32(desc);
        bool v2 = size >= 124;
        M.Fill(desc + 4, 0, (v2 ? 124u : 108u) - 4);
        M.Write32(desc, v2 ? 124u : 108u);
        uint flags = DDSD_CAPS | DDSD_HEIGHT | DDSD_WIDTH | DDSD_PITCH | DDSD_PIXELFORMAT;
        if (surfacePointer != 0) flags |= DDSD_LPSURFACE;
        if (s.HasSrcKey) { flags |= DDSD_CKSRCBLT; M.Write32(desc + 64, s.SrcKeyLow); M.Write32(desc + 68, s.SrcKeyHigh); }
        if (s.HasDestKey) { flags |= DDSD_CKDESTBLT; M.Write32(desc + 48, s.DestKeyLow); M.Write32(desc + 52, s.DestKeyHigh); }
        int backs = 0;
        if (s.IsPrimary) for (var b = s.Next; b != null && b != s; b = b.Next) backs++;
        if (backs > 0) { flags |= DDSD_BACKBUFFERCOUNT; M.Write32(desc + 20, (uint)backs); }
        M.Write32(desc + 4, flags);
        M.Write32(desc + 8, (uint)s.Height);
        M.Write32(desc + 12, (uint)s.Width);
        M.Write32(desc + 16, (uint)s.Pitch);
        M.Write32(desc + 36, surfacePointer);
        WritePixelFormat(desc + 72, s);
        M.Write32(desc + 104, s.Caps);
    }

    /// <summary>Fills a DDSURFACEDESC(2) for a display mode (EnumDisplayModes, GetDisplayMode).</summary>
    public static void WriteModeDesc(uint desc, bool v2, int w, int h, int bpp)
    {
        M.Fill(desc, 0, v2 ? 124u : 108u);
        M.Write32(desc, v2 ? 124u : 108u);
        M.Write32(desc + 4, DDSD_HEIGHT | DDSD_WIDTH | DDSD_PITCH | DDSD_PIXELFORMAT | DDSD_REFRESHRATE);
        M.Write32(desc + 8, (uint)h);
        M.Write32(desc + 12, (uint)w);
        M.Write32(desc + 16, (uint)((w * (bpp / 8) + 3) & ~3));
        M.Write32(desc + 24, 60);
        var tmp = new Surface { Owner = null!, Width = w, Height = h };
        SetPixelFormat(tmp, bpp);
        WritePixelFormat(desc + 72, tmp);
    }

    // ------------------------------------------------------------------ blitting

    static G.GdiRect FullRect(Surface s) => new(0, 0, s.Width, s.Height);

    static G.GdiRect? ReadRectOrNull(uint p) => p == 0 ? null : G.ReadRect(p);

    /// <summary>The window rectangles (in surface coordinates) a clipper allows, or null for "no clipping".</summary>
    static G.GdiRect[]? ClipRects(Surface dst)
    {
        var c = dst.Clipper;
        if (c == null) return null;
        if (c.ClipList != null) return c.ClipList;
        if (c.Hwnd != 0 && U32.Win(c.Hwnd) is { } w)
        {
            var (x, y) = U32.ClientOrigin(w);
            return [new G.GdiRect(x, y, x + w.ClientWidth, y + w.ClientHeight)];
        }
        return null;
    }

    static uint ReadPixel(ReadOnlySpan<byte> row, int x, int bytesPP) => bytesPP switch
    {
        1 => row[x],
        2 => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(row[(x * 2)..]),
        3 => (uint)(row[x * 3] | row[x * 3 + 1] << 8 | row[x * 3 + 2] << 16),
        _ => System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(row[(x * 4)..]),
    };

    static void WritePixel(byte[] row, int x, int bytesPP, uint v)
    {
        switch (bytesPP)
        {
            case 1: row[x] = (byte)v; break;
            case 2: BitConverter.TryWriteBytes(row.AsSpan(x * 2), (ushort)v); break;
            case 3: row[x * 3] = (byte)v; row[x * 3 + 1] = (byte)(v >> 8); row[x * 3 + 2] = (byte)(v >> 16); break;
            default: BitConverter.TryWriteBytes(row.AsSpan(x * 4), v); break;
        }
    }

    /// <summary>
    /// Blt and BltFast: copies (with nearest-neighbour stretching) or fills a rectangle, honouring source and
    /// destination colour keys and the destination's clipper. Source and destination may overlap.
    /// </summary>
    public static uint BltCore(Surface dst, G.GdiRect? dstRectArg, Surface? src, G.GdiRect? srcRectArg, uint flags, uint fx, bool fast)
    {
        var dr = dstRectArg ?? FullRect(dst);
        int bpp = dst.Bpp / 8;
        bool fill = (flags & DDBLT_COLORFILL) != 0 && !fast;
        if (!fill && src == null) return (flags & (DDBLT_ROP | DDBLT_DDFX)) != 0 ? DD_OK : DDERR_INVALIDPARAMS;
        if (!fill && src!.Bpp != dst.Bpp) return DDERR_INVALIDPIXELFORMAT;
        var sr = fill ? dr : srcRectArg ?? FullRect(src!);
        if (dr.IsEmpty || sr.IsEmpty) return DD_OK;

        // colour keys
        bool srcKey = !fill && (fast ? (flags & DDBLTFAST_SRCCOLORKEY) != 0 : (flags & (DDBLT_KEYSRC | DDBLT_KEYSRCOVERRIDE)) != 0);
        bool dstKey = fast ? (flags & DDBLTFAST_DESTCOLORKEY) != 0 : (flags & (DDBLT_KEYDEST | DDBLT_KEYDESTOVERRIDE)) != 0;
        uint skLow = 0, skHigh = 0, dkLow = 0, dkHigh = 0;
        if (srcKey)
        {
            if (!fast && (flags & DDBLT_KEYSRCOVERRIDE) != 0 && fx != 0) { skLow = M.Read32(fx + 92); skHigh = M.Read32(fx + 96); }
            else if (src!.HasSrcKey) { skLow = src.SrcKeyLow; skHigh = src.SrcKeyHigh; }
            else srcKey = false;
            if (skHigh < skLow) skHigh = skLow;
        }
        if (dstKey)
        {
            if (!fast && (flags & DDBLT_KEYDESTOVERRIDE) != 0 && fx != 0) { dkLow = M.Read32(fx + 84); dkHigh = M.Read32(fx + 88); }
            else if (dst.HasDestKey) { dkLow = dst.DestKeyLow; dkHigh = dst.DestKeyHigh; }
            else dstKey = false;
            if (dkHigh < dkLow) dkHigh = dkLow;
        }
        uint fillColor = fill && fx != 0 ? M.Read32(fx + 80) : 0;

        // clip the destination against the surface and the clipper; the source follows proportionally
        var clips = fast ? null : ClipRects(dst);
        var targets = clips ?? [FullRect(dst)];
        var srcPixels = fill ? null : ReadArea(src!, sr);
        foreach (var clip in targets)
        {
            var c = dr.Intersect(clip).Intersect(FullRect(dst));
            if (c.IsEmpty) continue;
            for (int y = c.Top; y < c.Bottom; y++)
            {
                uint rowAddr = dst.Address(c.Left, y);
                int n = c.Right - c.Left;
                byte[] row = M.ReadBytes(rowAddr, n * bpp);
                int sy = fill ? 0 : (int)((long)(y - dr.Top) * sr.Height / dr.Height);
                for (int i = 0; i < n; i++)
                {
                    int x = c.Left + i;
                    uint v;
                    if (fill) v = fillColor;
                    else
                    {
                        int sx = (int)((long)(x - dr.Left) * sr.Width / dr.Width);
                        v = srcPixels![sy * sr.Width + sx];
                        if (srcKey && v >= skLow && v <= skHigh) continue;
                    }
                    if (dstKey)
                    {
                        uint d = ReadPixel(row, i, bpp);
                        if (d < dkLow || d > dkHigh) continue;
                    }
                    WritePixel(row, i, bpp, v);
                }
                M.Write(rowAddr, row);
            }
        }
        if (dst.IsVisible) MarkDirty();
        return DD_OK;
    }

    /// <summary>Reads a rectangle of pixel values (clamped to the surface) into an array.</summary>
    static uint[] ReadArea(Surface s, G.GdiRect r)
    {
        int bpp = s.Bpp / 8;
        var result = new uint[r.Width * r.Height];
        for (int y = 0; y < r.Height; y++)
        {
            int sy = Math.Clamp(r.Top + y, 0, s.Height - 1);
            int x0 = Math.Clamp(r.Left, 0, s.Width), x1 = Math.Clamp(r.Right, 0, s.Width);
            if (x1 <= x0) continue;
            byte[] row = M.ReadBytes(s.Address(x0, sy), (x1 - x0) * bpp);
            for (int x = 0; x < r.Width; x++)
            {
                int sx = Math.Clamp(r.Left + x, x0, x1 - 1) - x0;
                result[y * r.Width + x] = ReadPixel(row, sx, bpp);
            }
        }
        return result;
    }

    // ------------------------------------------------------------------ flipping and vertical blank

    static long _nextVBlank;

    /// <summary>Waits for the next vertical blank of a 60 Hz display (keeps frame-paced programs at their speed).</summary>
    public static void WaitVBlank()
    {
        long now = Environment.TickCount64;
        if (_nextVBlank <= now) _nextVBlank = now + 16;
        else
        {
            E.Async.Sleep((uint)(_nextVBlank - now));
            _nextVBlank += 17;
        }
    }

    public static uint FlipCore(Surface front, uint flags)
    {
        if (front.Next == null || front.ChainFront != front) return DDERR_NOTFLIPPABLE;
        // rotate the memory: front <- back1 <- back2 … <- front
        var chain = new List<Surface> { front };
        for (var s = front.Next; s != null && s != front; s = s.Next) chain.Add(s);
        uint first = chain[0].Memory;
        for (int i = 0; i < chain.Count - 1; i++) chain[i].Memory = chain[i + 1].Memory;
        chain[^1].Memory = first;
        foreach (var s in chain) { if (s.Dc != 0) { E.Handles.Close(s.Dc); s.Dc = 0; } s.Uniqueness++; }
        MarkDirty();
        if ((flags & DDFLIP_NOVSYNC) == 0) WaitVBlank();
        return DD_OK;
    }

    // ------------------------------------------------------------------ presenting the primary surface

    static bool _dirty, _hooked;

    public static void MarkDirty()
    {
        _dirty = true;
        if (!_hooked) { _hooked = true; U32.BeforeScreenshot += Present; }
        U32.PumpDisplay(); // show the frame in the host window (at most 60 times per second)
    }

    /// <summary>Copies the primary surface into the cooperative window's off-screen bitmap (converted to 32 bit).</summary>
    public static void Present()
    {
        var dd = Current;
        var p = dd?.Primary;
        if (dd == null || p == null || !_dirty) return;
        var w = U32.Win(dd.CoopHwnd) ?? U32.Ui.TopLevel.FirstOrDefault(t => t.Visible);
        if (w == null) return;
        _dirty = false;
        var target = w.Surface;
        var px = target.EnsurePixels();
        int ox = 0, oy = 0;
        if (!dd.Exclusive) (ox, oy) = U32.ClientOrigin(w); // windowed: the primary surface is the whole desktop
        uint[] palette = new uint[256];
        if (p.Bpp == 8)
        {
            if (p.Palette != null)
                for (int i = 0; i < 256; i++) { uint e = p.Palette.Entries[i]; palette[i] = 0xFF000000u | ((e & 0xFF) << 16) | (e & 0xFF00) | ((e >> 16) & 0xFF); }
            else for (int i = 0; i < 256; i++) palette[i] = 0xFF000000u | (uint)(i * 0x010101);
        }
        int bpp = p.Bpp / 8;
        for (int y = 0; y < target.Height; y++)
        {
            int sy = y + oy;
            if (sy < 0 || sy >= p.Height) continue;
            int x0 = Math.Max(0, ox), x1 = Math.Min(p.Width, ox + target.Width);
            if (x1 <= x0) continue;
            var row = M.ReadSpan(p.Address(x0, sy), (x1 - x0) * bpp);
            int baseIndex = y * target.Width + (x0 - ox);
            if (bpp == 4)
            {
                // the host ignores the alpha byte: a plain copy
                System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(row).CopyTo(px.AsSpan(baseIndex, x1 - x0));
                continue;
            }
            if (bpp == 1)
            {
                var dst = px.AsSpan(baseIndex, x1 - x0);
                for (int i = 0; i < dst.Length; i++) dst[i] = palette[row[i]];
                continue;
            }
            for (int sx = x0; sx < x1; sx++)
            {
                uint v = ReadPixel(row, sx - x0, bpp);
                uint argb = p.Bpp switch
                {
                    8 => palette[v & 0xFF],
                    16 => Rgb565(v),
                    _ => 0xFF000000u | (v & 0xFFFFFF),
                };
                px[y * target.Width + (sx - ox)] = argb;
            }
        }
    }

    /// <summary>Converts an RGB565 pixel to 0xFFRRGGBB (the low bits are filled from the high bits).</summary>
    static uint Rgb565(uint v)
    {
        uint r = (v >> 11) & 31, g = (v >> 5) & 63, b = v & 31;
        return 0xFF000000u | (((r << 3) | (r >> 2)) << 16) | (((g << 2) | (g >> 4)) << 8) | ((b << 3) | (b >> 2));
    }

    // ------------------------------------------------------------------ GDI access to surfaces

    /// <summary>IDirectDrawSurface::GetDC: a GDI DC whose bitmap is the surface memory (a DIB section).</summary>
    public static uint SurfaceDc(Surface s)
    {
        if (s.Dc != 0) return s.Dc;
        var bmp = new G.GdiBitmap
        {
            Width = s.Width, Height = s.Height, BitsPerPixel = (ushort)s.Bpp, IsDibSection = true, DibBitsPtr = s.Memory,
            DibStride = s.Pitch, DibTopDown = true, IsStock = true,
            DibCompression = s.Bpp is 16 or 32 ? G.BI_BITFIELDS : G.BI_RGB,
            MaskR = s.Bpp == 8 ? 0 : s.MaskR, MaskG = s.Bpp == 8 ? 0 : s.MaskG, MaskB = s.Bpp == 8 ? 0 : s.MaskB,
        };
        if (s.Bpp == 8)
        {
            var pal = s.Palette ?? s.Owner.Primary?.Palette;
            bmp.DibPalette = new uint[256];
            for (int i = 0; i < 256; i++)
            {
                uint e = pal?.Entries[i] ?? (uint)(i * 0x010101);
                bmp.DibPalette[i] = 0xFF000000u | ((e & 0xFF) << 16) | (e & 0xFF00) | ((e >> 16) & 0xFF);
            }
        }
        bmp.Handle = E.Handles.Add(bmp);
        var dc = new G.GdiDc();
        G.State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        s.Dc = dc.Handle;
        return s.Dc;
    }

    public static G.GdiRect? Rect(uint p) => ReadRectOrNull(p);
}
