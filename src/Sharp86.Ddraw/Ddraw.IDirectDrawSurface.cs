using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ddraw.dll: the IDirectDrawSurface interfaces.</content>
public static partial class Ddraw
{
    /// <summary>Attaches a surface (e.g. a z-buffer).</summary>
    [ComMethod("IDirectDrawSurface", "AddAttachedSurface")]
    [ComMethod("IDirectDrawSurface2", "AddAttachedSurface")]
    [ComMethod("IDirectDrawSurface3", "AddAttachedSurface")]
    [ComMethod("IDirectDrawSurface4", "AddAttachedSurface")]
    [ComMethod("IDirectDrawSurface7", "AddAttachedSurface")]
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
    [ComMethod("IDirectDrawSurface", "DeleteAttachedSurface")]
    [ComMethod("IDirectDrawSurface2", "DeleteAttachedSurface")]
    [ComMethod("IDirectDrawSurface3", "DeleteAttachedSurface")]
    [ComMethod("IDirectDrawSurface4", "DeleteAttachedSurface")]
    [ComMethod("IDirectDrawSurface7", "DeleteAttachedSurface")]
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
    [ComMethod("IDirectDrawSurface", "EnumAttachedSurfaces")]
    [ComMethod("IDirectDrawSurface2", "EnumAttachedSurfaces")]
    [ComMethod("IDirectDrawSurface3", "EnumAttachedSurfaces")]
    [ComMethod("IDirectDrawSurface4", "EnumAttachedSurfaces")]
    [ComMethod("IDirectDrawSurface7", "EnumAttachedSurfaces")]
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
    [ComMethod("IDirectDrawSurface", "GetAttachedSurface")]
    [ComMethod("IDirectDrawSurface2", "GetAttachedSurface")]
    [ComMethod("IDirectDrawSurface3", "GetAttachedSurface")]
    [ComMethod("IDirectDrawSurface4", "GetAttachedSurface")]
    [ComMethod("IDirectDrawSurface7", "GetAttachedSurface")]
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
    [ComMethod("IDirectDrawSurface", "GetCaps")]
    [ComMethod("IDirectDrawSurface2", "GetCaps")]
    [ComMethod("IDirectDrawSurface3", "GetCaps")]
    [ComMethod("IDirectDrawSurface4", "GetCaps")]
    [ComMethod("IDirectDrawSurface7", "GetCaps")]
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
    [ComMethod("IDirectDrawSurface", "GetDC")]
    [ComMethod("IDirectDrawSurface2", "GetDC")]
    [ComMethod("IDirectDrawSurface3", "GetDC")]
    [ComMethod("IDirectDrawSurface4", "GetDC")]
    [ComMethod("IDirectDrawSurface7", "GetDC")]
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
    [ComMethod("IDirectDrawSurface2", "GetDDInterface")]
    [ComMethod("IDirectDrawSurface3", "GetDDInterface")]
    [ComMethod("IDirectDrawSurface4", "GetDDInterface")]
    [ComMethod("IDirectDrawSurface7", "GetDDInterface")]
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
    [ComMethod("IDirectDrawSurface", "GetPixelFormat")]
    [ComMethod("IDirectDrawSurface2", "GetPixelFormat")]
    [ComMethod("IDirectDrawSurface3", "GetPixelFormat")]
    [ComMethod("IDirectDrawSurface4", "GetPixelFormat")]
    [ComMethod("IDirectDrawSurface7", "GetPixelFormat")]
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
    [ComMethod("IDirectDrawSurface", "GetSurfaceDesc")]
    [ComMethod("IDirectDrawSurface2", "GetSurfaceDesc")]
    [ComMethod("IDirectDrawSurface3", "GetSurfaceDesc")]
    [ComMethod("IDirectDrawSurface4", "GetSurfaceDesc")]
    [ComMethod("IDirectDrawSurface7", "GetSurfaceDesc")]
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
    [ComMethod("IDirectDrawSurface", "Initialize")]
    [ComMethod("IDirectDrawSurface2", "Initialize")]
    [ComMethod("IDirectDrawSurface3", "Initialize")]
    [ComMethod("IDirectDrawSurface4", "Initialize")]
    [ComMethod("IDirectDrawSurface7", "Initialize")]
    public static uint IDirectDrawSurface_Initialize(uint self, uint dd, uint desc) => DDERR_ALREADYINITIALIZED;

    /// <summary>Checks whether the surface memory was lost (never).</summary>
    [ComMethod("IDirectDrawSurface", "IsLost")]
    [ComMethod("IDirectDrawSurface2", "IsLost")]
    [ComMethod("IDirectDrawSurface3", "IsLost")]
    [ComMethod("IDirectDrawSurface4", "IsLost")]
    [ComMethod("IDirectDrawSurface7", "IsLost")]
    public static uint IDirectDrawSurface_IsLost(uint self) => DD_OK;

    /// <summary>Returns a pointer to the surface memory (it stays valid; the surface lives in guest memory).</summary>
    [ComMethod("IDirectDrawSurface", "Lock")]
    [ComMethod("IDirectDrawSurface2", "Lock")]
    [ComMethod("IDirectDrawSurface3", "Lock")]
    [ComMethod("IDirectDrawSurface4", "Lock")]
    [ComMethod("IDirectDrawSurface7", "Lock")]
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
    [ComMethod("IDirectDrawSurface2", "PageLock")]
    [ComMethod("IDirectDrawSurface3", "PageLock")]
    [ComMethod("IDirectDrawSurface4", "PageLock")]
    [ComMethod("IDirectDrawSurface7", "PageLock")]
    public static uint IDirectDrawSurface_PageLock(uint self, uint flags) => DD_OK;

    /// <summary>Unlocks system memory pages.</summary>
    [ComMethod("IDirectDrawSurface2", "PageUnlock")]
    [ComMethod("IDirectDrawSurface3", "PageUnlock")]
    [ComMethod("IDirectDrawSurface4", "PageUnlock")]
    [ComMethod("IDirectDrawSurface7", "PageUnlock")]
    public static uint IDirectDrawSurface_PageUnlock(uint self, uint flags) => DD_OK;

    /// <summary>Releases the DC from GetDC.</summary>
    [ComMethod("IDirectDrawSurface", "ReleaseDC")]
    [ComMethod("IDirectDrawSurface2", "ReleaseDC")]
    [ComMethod("IDirectDrawSurface3", "ReleaseDC")]
    [ComMethod("IDirectDrawSurface4", "ReleaseDC")]
    [ComMethod("IDirectDrawSurface7", "ReleaseDC")]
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
    [ComMethod("IDirectDrawSurface", "Restore")]
    [ComMethod("IDirectDrawSurface2", "Restore")]
    [ComMethod("IDirectDrawSurface3", "Restore")]
    [ComMethod("IDirectDrawSurface4", "Restore")]
    [ComMethod("IDirectDrawSurface7", "Restore")]
    public static uint IDirectDrawSurface_Restore(uint self) => DD_OK;

    /// <summary>Lets the surface use memory provided by the program.</summary>
    [ComMethod("IDirectDrawSurface4", "SetSurfaceDesc")]
    [ComMethod("IDirectDrawSurface7", "SetSurfaceDesc")]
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
    [ComMethod("IDirectDrawSurface", "Unlock")]
    [ComMethod("IDirectDrawSurface2", "Unlock")]
    [ComMethod("IDirectDrawSurface3", "Unlock")]
    [ComMethod("IDirectDrawSurface4", "Unlock")]
    [ComMethod("IDirectDrawSurface7", "Unlock")]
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
