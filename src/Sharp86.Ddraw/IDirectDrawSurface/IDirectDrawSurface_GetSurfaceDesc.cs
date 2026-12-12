using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the description of the surface (size, pitch, pixel format, capabilities).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetSurfaceDesc"), ComMethod("IDirectDrawSurface2", "GetSurfaceDesc"), ComMethod("IDirectDrawSurface3", "GetSurfaceDesc"), ComMethod("IDirectDrawSurface4", "GetSurfaceDesc"), ComMethod("IDirectDrawSurface7", "GetSurfaceDesc")]
public static class IDirectDrawSurface_GetSurfaceDesc
{
    public static uint Call(uint self, uint desc)
    {
        var s = Surf(self);
        if (s == null || desc == 0) return DDERR_INVALIDPARAMS;
        WriteDesc(desc, s);
        return DD_OK;
    }
}
