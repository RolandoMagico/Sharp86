using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the capabilities (DDSCAPS) of the surface.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetCaps"), ComMethod("IDirectDrawSurface2", "GetCaps"), ComMethod("IDirectDrawSurface3", "GetCaps"), ComMethod("IDirectDrawSurface4", "GetCaps"), ComMethod("IDirectDrawSurface7", "GetCaps")]
public static class IDirectDrawSurface_GetCaps
{
    public static uint Call(uint self, uint caps)
    {
        var s = Surf(self);
        if (s == null || caps == 0) return DDERR_INVALIDPARAMS;
        if (VersionOf(self) >= 4) M.Fill(caps, 0, 16);
        M.Write32(caps, s.Caps);
        return DD_OK;
    }
}
