using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ddraw.dll: creating and describing surfaces.</content>
public static partial class Ddraw
{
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
        s.Pitch = ((s.Width * (s.Bpp / 8)) + 3) & ~3;
        uint size = (uint)Math.Max(1, s.Pitch * s.Height);
        s.Memory = E.Space.Allocate(0, size, true, 0x04);
        return s.Memory != 0;
    }

    /// <summary>IDirectDraw*::CreateSurface: primary surface (with flipping chain), off-screen surfaces, textures, z-buffers.</summary>
    public static uint CreateSurfaceCore(uint ddSelf, uint desc, uint ppSurface, uint outer)
    {
        var dd = Draw(ddSelf);
        if (dd == null || desc == 0 || ppSurface == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        M.Write32(ppSurface, 0);
        if (outer != 0)
        {
            return DDERR_NOAGGREGATION;
        }

        uint flags = M.Read32(desc + 4);
        uint caps = (flags & DDSD_CAPS) != 0 ? M.Read32(desc + 104) : 0;
        int version = VersionOf(ddSelf) is 4 or 7 ? VersionOf(ddSelf) : 1;
        bool primary = (caps & DDSCAPS_PRIMARYSURFACE) != 0;

        int width, height, bpp;
        if (primary)
        {
            width = User32.ScreenWidth;
            height = User32.ScreenHeight;
            bpp = User32.ScreenBpp;
        }
        else
        {
            if ((flags & (DDSD_WIDTH | DDSD_HEIGHT)) != (DDSD_WIDTH | DDSD_HEIGHT))
            {
                return DDERR_INVALIDPARAMS;
            }

            width = (int)M.Read32(desc + 12);
            height = (int)M.Read32(desc + 8);
            bpp = User32.ScreenBpp;
            if ((flags & DDSD_PIXELFORMAT) != 0)
            {
                uint pfFlags = M.Read32(desc + 72 + 4);
                bpp = (int)M.Read32(desc + 72 + 12);
                if ((pfFlags & DDPF_PALETTEINDEXED8) != 0)
                {
                    bpp = 8;
                }

                if ((pfFlags & DDPF_FOURCC) != 0)
                {
                    return DDERR_INVALIDPIXELFORMAT;
                }
            }

            if (width <= 0 || height <= 0 || width > 16384 || height > 16384 || bpp is not (8 or 16 or 24 or 32))
            {
                return DDERR_INVALIDPARAMS;
            }
        }

        var s = new Surface { Owner = dd, Width = width, Height = height, RefCount = 0 };
        SetPixelFormat(s, bpp);
        if (!primary && (flags & DDSD_PIXELFORMAT) != 0 && bpp > 8)
        {
            s.MaskR = M.Read32(desc + 72 + 16);
            s.MaskG = M.Read32(desc + 72 + 20);
            s.MaskB = M.Read32(desc + 72 + 24);
            s.MaskA = M.Read32(desc + 72 + 28);
            if (s.MaskR == 0 && s.MaskG == 0 && s.MaskB == 0)
            {
                SetPixelFormat(s, bpp);
            }

            if (s.MaskA != 0)
            {
                s.PfFlags |= DDPF_ALPHAPIXELS;
            }
        }

        s.Caps = caps | (primary ? DDSCAPS_VISIBLE | DDSCAPS_FRONTBUFFER : 0) | ((caps & DDSCAPS_SYSTEMMEMORY) == 0 ? DDSCAPS_VIDEOMEMORY | DDSCAPS_LOCALVIDMEM : 0);
        if (!primary && (caps & (DDSCAPS_TEXTURE | DDSCAPS_ZBUFFER | DDSCAPS_3DDEVICE | DDSCAPS_OFFSCREENPLAIN)) == 0)
        {
            s.Caps |= DDSCAPS_OFFSCREENPLAIN;
        }

        if (!Allocate(s))
        {
            return DDERR_OUTOFMEMORY;
        }

        if ((flags & DDSD_CKSRCBLT) != 0)
        {
            s.HasSrcKey = true;
            s.SrcKeyLow = M.Read32(desc + 64);
            s.SrcKeyHigh = M.Read32(desc + 68);
        }

        if ((flags & DDSD_CKDESTBLT) != 0)
        {
            s.HasDestKey = true;
            s.DestKeyLow = M.Read32(desc + 48);
            s.DestKeyHigh = M.Read32(desc + 52);
        }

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
                if (!Allocate(b))
                {
                    return DDERR_OUTOFMEMORY;
                }

                prev.Next = b;
                prev = b;
            }

            if (backs > 0)
            {
                prev.Next = s; // circular chain
            }

            dd.Primary = s;
            Trace($"primary surface {width}x{height}x{bpp}, {backs} back buffer(s)");
        }
        else
        {
            Trace($"surface {width}x{height}x{bpp} caps=0x{s.Caps:X} at 0x{s.Memory:X8}");
        }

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
        if (surfacePointer != 0)
        {
            flags |= DDSD_LPSURFACE;
        }

        if (s.HasSrcKey)
        {
            flags |= DDSD_CKSRCBLT;
            M.Write32(desc + 64, s.SrcKeyLow);
            M.Write32(desc + 68, s.SrcKeyHigh);
        }

        if (s.HasDestKey)
        {
            flags |= DDSD_CKDESTBLT;
            M.Write32(desc + 48, s.DestKeyLow);
            M.Write32(desc + 52, s.DestKeyHigh);
        }

        int backs = 0;
        if (s.IsPrimary)
        {
            for (var b = s.Next; b != null && b != s; b = b.Next)
            {
                backs++;
            }
        }

        if (backs > 0)
        {
            flags |= DDSD_BACKBUFFERCOUNT;
            M.Write32(desc + 20, (uint)backs);
        }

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
        M.Write32(desc + 16, (uint)(((w * (bpp / 8)) + 3) & ~3));
        M.Write32(desc + 24, 60);
        var tmp = new Surface { Owner = null!, Width = w, Height = h };
        SetPixelFormat(tmp, bpp);
        WritePixelFormat(desc + 72, tmp);
    }
}
