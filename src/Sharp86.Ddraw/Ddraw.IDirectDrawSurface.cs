using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ddraw.dll: the IDirectDrawSurface interfaces.</content>
public static partial class Ddraw
{
    /// <summary>Attaches a surface (e.g. a z-buffer).</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_AddAttachedSurface(uint self, uint attach)
    {
        var s = Surf(self);
        var a = Surf(attach);
        if (s == null || a == null)
        {
            return DDERR_INVALIDPARAMS;
        }

        if (!s.Attached.Contains(a))
        {
            s.Attached.Add(a);
            a.RefCount++;
        }

        return DD_OK;
    }

    /// <summary>Detaches a surface.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_DeleteAttachedSurface(uint self, uint flags, uint attach)
    {
        var s = Surf(self);
        if (s == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        if (attach == 0)
        {
            s.Attached.Clear();
        }
        else if (Surf(attach) is { } a)
        {
            s.Attached.Remove(a);
        }

        return DD_OK;
    }

    /// <summary>Calls a callback for every attached surface.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_EnumAttachedSurfaces(uint self, uint context, uint callback)
    {
        var s = Surf(self);
        if (s == null || callback == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        var list = new List<Surface>(s.Attached);
        if (s.Next != null && s.Next != s.ChainFront)
        {
            list.Insert(0, s.Next);
        }

        uint desc = E.ProcessHeap.Alloc(124, true);
        try
        {
            foreach (var a in list)
            {
                M.Write32(desc, VersionOf(self) >= 4 ? 124u : 108u);
                WriteDesc(desc, a);
                if (E.CallGuest(callback, Expose(a, VersionOf(self)), desc, context) == 0)
                {
                    break;
                }
            }
        }
        finally
        {
            E.ProcessHeap.Free(desc);
        }

        return DD_OK;
    }

    /// <summary>Returns an attached surface with the given capabilities (the back buffer of a flipping chain).</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetAttachedSurface(uint self, uint caps, uint ppSurface)
    {
        var s = Surf(self);
        if (s == null || caps == 0 || ppSurface == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        M.Write32(ppSurface, 0);
        uint want = M.Read32(caps);
        Surface? found = null;
        if (s.Next != null && s.Next != s.ChainFront && ((s.Next.Caps & want) == want || (want & DDSCAPS_BACKBUFFER) != 0))
        {
            found = s.Next;
        }

        found ??= s.Attached.FirstOrDefault(a => (a.Caps & want) == want);
        if (found == null)
        {
            return DDERR_NOTFOUND;
        }

        M.Write32(ppSurface, Expose(found, VersionOf(self)));
        return DD_OK;
    }

    /// <summary>Returns the capabilities (DDSCAPS) of the surface.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetCaps(uint self, uint caps)
    {
        var s = Surf(self);
        if (s == null || caps == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        if (VersionOf(self) >= 4)
        {
            M.Fill(caps, 0, 16);
        }

        M.Write32(caps, s.Caps);
        return DD_OK;
    }

    /// <summary>Returns a GDI DC that draws directly into the surface memory.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetDC(uint self, uint phdc)
    {
        var s = Surf(self);
        if (s == null || phdc == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        if (s.Dc != 0)
        {
            return DDERR_DCALREADYCREATED;
        }

        M.Write32(phdc, SurfaceDc(s));
        return DD_OK;
    }

    /// <summary>Returns the DirectDraw object that created the surface.</summary>
    [ComMethod("IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetDDInterface(uint self, uint ppDD)
    {
        var s = Surf(self);
        if (s == null || ppDD == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        s.Owner.RefCount++;
        M.Write32(ppDD, s.Owner.Pointers.Values.First());
        return DD_OK;
    }

    /// <summary>Returns the pixel format of the surface.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetPixelFormat(uint self, uint pf)
    {
        var s = Surf(self);
        if (s == null || pf == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        WritePixelFormat(pf, s);
        return DD_OK;
    }

    /// <summary>Returns the description of the surface (size, pitch, pixel format, capabilities).</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_GetSurfaceDesc(uint self, uint desc)
    {
        var s = Surf(self);
        if (s == null || desc == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        WriteDesc(desc, s);
        return DD_OK;
    }

    /// <summary>Initializes a surface (already initialized).</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_Initialize(uint self, uint dd, uint desc) => DDERR_ALREADYINITIALIZED;

    /// <summary>Checks whether the surface memory was lost (never).</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_IsLost(uint self) => DD_OK;

    /// <summary>Returns a pointer to the surface memory (it stays valid; the surface lives in guest memory).</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_Lock(uint self, uint rect, uint desc, uint flags, uint hEvent)
    {
        var s = Surf(self);
        if (s == null || desc == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        var r = Rect(rect);
        uint ptr = r is { } rr ? s.Address(rr.Left, rr.Top) : s.Memory;
        WriteDesc(desc, s, ptr);
        s.LockCount++;
        return DD_OK;
    }

    /// <summary>Locks system memory pages for DMA (nothing to do).</summary>
    [ComMethod("IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_PageLock(uint self, uint flags) => DD_OK;

    /// <summary>Unlocks system memory pages.</summary>
    [ComMethod("IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_PageUnlock(uint self, uint flags) => DD_OK;

    /// <summary>Releases the DC from GetDC.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_ReleaseDC(uint self, uint hdc)
    {
        var s = Surf(self);
        if (s == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        if (s.Dc == 0 || s.Dc != hdc)
        {
            return DDERR_NODC;
        }

        E.Handles.Close(s.Dc);
        s.Dc = 0;
        if (s.IsVisible)
        {
            MarkDirty();
        }

        return DD_OK;
    }

    /// <summary>Restores lost surface memory (it is never lost).</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_Restore(uint self) => DD_OK;

    /// <summary>Lets the surface use memory provided by the program.</summary>
    [ComMethod("IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_SetSurfaceDesc(uint self, uint desc, uint flags)
    {
        var s = Surf(self);
        if (s == null || desc == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        uint f = M.Read32(desc + 4);
        if ((f & DDSD_LPSURFACE) == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        s.FreeMemory();
        s.Memory = M.Read32(desc + 36);
        s.OwnsMemory = false;
        if ((f & DDSD_WIDTH) != 0)
        {
            s.Width = (int)M.Read32(desc + 12);
        }

        if ((f & DDSD_HEIGHT) != 0)
        {
            s.Height = (int)M.Read32(desc + 8);
        }

        s.Pitch = (f & DDSD_PITCH) != 0 ? (int)M.Read32(desc + 16) : ((s.Width * (s.Bpp / 8)) + 3) & ~3;
        return DD_OK;
    }

    /// <summary>Ends direct access to the surface memory.</summary>
    [ComMethod("IDirectDrawSurface", "IDirectDrawSurface2", "IDirectDrawSurface3", "IDirectDrawSurface4", "IDirectDrawSurface7")]
    public static uint IDirectDrawSurface_Unlock(uint self, uint rect)
    {
        var s = Surf(self);
        if (s == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        if (s.LockCount > 0)
        {
            s.LockCount--;
        }

        if (s.IsVisible)
        {
            MarkDirty();
        }

        return DD_OK;
    }
}
