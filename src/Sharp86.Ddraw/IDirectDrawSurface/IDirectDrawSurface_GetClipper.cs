using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the attached clipper.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetClipper"), ComMethod("IDirectDrawSurface2", "GetClipper"), ComMethod("IDirectDrawSurface3", "GetClipper"), ComMethod("IDirectDrawSurface4", "GetClipper"), ComMethod("IDirectDrawSurface7", "GetClipper")]
public static class IDirectDrawSurface_GetClipper
{
    public static uint Call(uint self, uint ppClipper)
    {
        var s = Surf(self);
        if (s?.Clipper == null) { if (ppClipper != 0) M.Write32(ppClipper, 0); return DDERR_NOCLIPPERATTACHED; }
        s.Clipper.RefCount++;
        M.Write32(ppClipper, E.Com.Expose(s.Clipper, "IDirectDrawClipper"));
        return DD_OK;
    }
}
