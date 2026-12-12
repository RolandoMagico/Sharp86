using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Attaches a clipper (or detaches it with NULL).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "SetClipper"), ComMethod("IDirectDrawSurface2", "SetClipper"), ComMethod("IDirectDrawSurface3", "SetClipper"), ComMethod("IDirectDrawSurface4", "SetClipper"), ComMethod("IDirectDrawSurface7", "SetClipper")]
public static class IDirectDrawSurface_SetClipper
{
    public static uint Call(uint self, uint clipper)
    {
        var s = Surf(self);
        if (s == null) return DDERR_INVALIDOBJECT;
        s.Clipper = clipper == 0 ? null : Clip(clipper);
        return DD_OK;
    }
}
