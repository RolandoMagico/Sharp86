using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the DirectDraw object that created the surface.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface2", "GetDDInterface"), ComMethod("IDirectDrawSurface3", "GetDDInterface"), ComMethod("IDirectDrawSurface4", "GetDDInterface"), ComMethod("IDirectDrawSurface7", "GetDDInterface")]
public static class IDirectDrawSurface_GetDDInterface
{
    public static uint Call(uint self, uint ppDD)
    {
        var s = Surf(self);
        if (s == null || ppDD == 0) return DDERR_INVALIDPARAMS;
        s.Owner.RefCount++;
        M.Write32(ppDD, s.Owner.Pointers.Values.First());
        return DD_OK;
    }
}
