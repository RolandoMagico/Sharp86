using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns a GDI DC that draws directly into the surface memory.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetDC"), ComMethod("IDirectDrawSurface2", "GetDC"), ComMethod("IDirectDrawSurface3", "GetDC"), ComMethod("IDirectDrawSurface4", "GetDC"), ComMethod("IDirectDrawSurface7", "GetDC")]
public static class IDirectDrawSurface_GetDC
{
    public static uint Call(uint self, uint phdc)
    {
        var s = Surf(self);
        if (s == null || phdc == 0) return DDERR_INVALIDPARAMS;
        if (s.Dc != 0) return DDERR_DCALREADYCREATED;
        M.Write32(phdc, SurfaceDc(s));
        return DD_OK;
    }
}
