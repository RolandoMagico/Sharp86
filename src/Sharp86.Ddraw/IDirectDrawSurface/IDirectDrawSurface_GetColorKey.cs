using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns a colour key of the surface.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetColorKey"), ComMethod("IDirectDrawSurface2", "GetColorKey"), ComMethod("IDirectDrawSurface3", "GetColorKey"), ComMethod("IDirectDrawSurface4", "GetColorKey"), ComMethod("IDirectDrawSurface7", "GetColorKey")]
public static class IDirectDrawSurface_GetColorKey
{
    public static uint Call(uint self, uint flags, uint key)
    {
        var s = Surf(self);
        if (s == null || key == 0) return DDERR_INVALIDPARAMS;
        if ((flags & DDCKEY_SRCBLT) != 0 && s.HasSrcKey) { M.Write32(key, s.SrcKeyLow); M.Write32(key + 4, s.SrcKeyHigh); return DD_OK; }
        if ((flags & DDCKEY_DESTBLT) != 0 && s.HasDestKey) { M.Write32(key, s.DestKeyLow); M.Write32(key + 4, s.DestKeyHigh); return DD_OK; }
        return DDERR_NOCOLORKEY;
    }
}
