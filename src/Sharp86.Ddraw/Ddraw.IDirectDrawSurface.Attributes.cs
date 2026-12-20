using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ddraw.dll: IDirectDrawSurface: colour key, clipper, palette, private data and other attributes.</content>
public static partial class Ddraw
{
    /// <summary>Changes the uniqueness value.</summary>
    [ComMethod("IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_ChangeUniquenessValue(uint self)
    {
        if (Surf(self) is { } s)
        {
            s.Uniqueness++;
        }

        return DD_OK;
    }

    /// <summary>Frees private data of the surface.</summary>
    [ComMethod("IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_FreePrivateData(uint self, uint guid) => DD_OK;

    /// <summary>Returns the attached clipper.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetClipper(uint self, uint ppClipper)
    {
        var s = Surf(self);
        if (s?.Clipper == null)
        {
            M.WriteOptional32(ppClipper, 0);

            return DDERR_NOCLIPPERATTACHED;
        }

        s.Clipper.RefCount++;
        M.Write32(ppClipper, E.Com.Expose(s.Clipper, "IDirectDrawClipper"));
        return DD_OK;
    }

    /// <summary>Returns a colour key of the surface.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetColorKey(uint self, uint flags, uint key)
    {
        var s = Surf(self);
        if (s == null || key == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        if ((flags & DDCKEY_SRCBLT) != 0 && s.HasSrcKey)
        {
            M.Write32(key, s.SrcKeyLow);
            M.Write32(key + 4, s.SrcKeyHigh);
            return DD_OK;
        }

        if ((flags & DDCKEY_DESTBLT) != 0 && s.HasDestKey)
        {
            M.Write32(key, s.DestKeyLow);
            M.Write32(key + 4, s.DestKeyHigh);
            return DD_OK;
        }

        return DDERR_NOCOLORKEY;
    }

    /// <summary>Returns the maximum mipmap level of detail.</summary>
    [ComMethod("IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetLOD(uint self, uint pLod)
    {
        M.WriteOptional32(pLod, 0);

        return DD_OK;
    }

    /// <summary>Returns the attached palette.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetPalette(uint self, uint ppPalette)
    {
        var s = Surf(self);
        if (s?.Palette == null)
        {
            M.WriteOptional32(ppPalette, 0);

            return DDERR_NOPALETTEATTACHED;
        }

        s.Palette.RefCount++;
        M.Write32(ppPalette, E.Com.Expose(s.Palette, "IDirectDrawPalette"));
        return DD_OK;
    }

    /// <summary>Returns the texture management priority.</summary>
    [ComMethod("IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetPriority(uint self, uint pPriority)
    {
        M.WriteOptional32(pPriority, 0);

        return DD_OK;
    }

    /// <summary>Returns private data of the surface (none).</summary>
    [ComMethod("IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetPrivateData(uint self, uint guid, uint buf, uint pSize) => DDERR_NOTFOUND;

    /// <summary>Returns a value that changes whenever the surface contents change.</summary>
    [ComMethod("IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetUniquenessValue(uint self, uint pValue)
    {
        M.WriteOptional32(pValue, Surf(self)?.Uniqueness ?? 0);

        return DD_OK;
    }

    /// <summary>Attaches a clipper (or detaches it with NULL).</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_SetClipper(uint self, uint clipper)
    {
        var s = Surf(self);
        if (s == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        s.Clipper = clipper == 0 ? null : Clip(clipper);
        return DD_OK;
    }

    /// <summary>Sets (or removes) the source or destination colour key.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_SetColorKey(uint self, uint flags, uint key)
    {
        var s = Surf(self);
        if (s == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        bool set = key != 0;
        uint lo = set ? M.Read32(key) : 0, hi = set ? M.Read32(key + 4) : 0;
        if ((flags & DDCKEY_COLORSPACE) == 0)
        {
            hi = lo;
        }

        if ((flags & DDCKEY_SRCBLT) != 0)
        {
            s.HasSrcKey = set;
            s.SrcKeyLow = lo;
            s.SrcKeyHigh = hi;
        }

        if ((flags & DDCKEY_DESTBLT) != 0)
        {
            s.HasDestKey = set;
            s.DestKeyLow = lo;
            s.DestKeyHigh = hi;
        }

        return DD_OK;
    }

    /// <summary>Sets the maximum mipmap level of detail.</summary>
    [ComMethod("IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_SetLOD(uint self, uint lod) => DD_OK;

    /// <summary>Attaches a palette (to an 8-bit surface; for the primary surface it becomes the display palette).</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_SetPalette(uint self, uint palette)
    {
        var s = Surf(self);
        if (s == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        var p = palette == 0 ? null : Pal(palette);
        if (p != null)
        {
            p.RefCount++;
        }

        s.Palette = p;
        if (s.ChainFront != null)
        {
            for (var b = s.Next; b != null && b != s; b = b.Next)
            {
                b.Palette = p;
            }
        }

        if (s.IsVisible)
        {
            MarkDirty();
        }

        return DD_OK;
    }

    /// <summary>Sets the texture management priority.</summary>
    [ComMethod("IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_SetPriority(uint self, uint priority) => DD_OK;

    /// <summary>Stores private data with the surface (accepted, not kept).</summary>
    [ComMethod("IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_SetPrivateData(uint self, uint guid, uint data, uint size, uint flags) => DD_OK;
}
