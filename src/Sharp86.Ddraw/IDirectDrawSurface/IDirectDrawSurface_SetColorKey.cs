using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Sets (or removes) the source or destination colour key.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "SetColorKey"), ComMethod("IDirectDrawSurface2", "SetColorKey"), ComMethod("IDirectDrawSurface3", "SetColorKey"), ComMethod("IDirectDrawSurface4", "SetColorKey"), ComMethod("IDirectDrawSurface7", "SetColorKey")]
public static class IDirectDrawSurface_SetColorKey
{
    public static uint Call(uint self, uint flags, uint key)
    {
        var s = Surf(self);
        if (s == null) return DDERR_INVALIDOBJECT;
        bool set = key != 0;
        uint lo = set ? M.Read32(key) : 0, hi = set ? M.Read32(key + 4) : 0;
        if ((flags & DDCKEY_COLORSPACE) == 0) hi = lo;
        if ((flags & DDCKEY_SRCBLT) != 0) { s.HasSrcKey = set; s.SrcKeyLow = lo; s.SrcKeyHigh = hi; }
        if ((flags & DDCKEY_DESTBLT) != 0) { s.HasDestKey = set; s.DestKeyLow = lo; s.DestKeyHigh = hi; }
        return DD_OK;
    }
}
