using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the pixel format of the surface.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetPixelFormat"), ComMethod("IDirectDrawSurface2", "GetPixelFormat"), ComMethod("IDirectDrawSurface3", "GetPixelFormat"), ComMethod("IDirectDrawSurface4", "GetPixelFormat"), ComMethod("IDirectDrawSurface7", "GetPixelFormat")]
public static class IDirectDrawSurface_GetPixelFormat
{
    public static uint Call(uint self, uint pf)
    {
        var s = Surf(self);
        if (s == null || pf == 0) return DDERR_INVALIDPARAMS;
        WritePixelFormat(pf, s);
        return DD_OK;
    }
}
