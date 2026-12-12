using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Ends direct access to the surface memory.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "Unlock"), ComMethod("IDirectDrawSurface2", "Unlock"), ComMethod("IDirectDrawSurface3", "Unlock"), ComMethod("IDirectDrawSurface4", "Unlock"), ComMethod("IDirectDrawSurface7", "Unlock")]
public static class IDirectDrawSurface_Unlock
{
    public static uint Call(uint self, uint rect)
    {
        var s = Surf(self);
        if (s == null) return DDERR_INVALIDOBJECT;
        if (s.LockCount > 0) s.LockCount--;
        if (s.IsVisible) MarkDirty();
        return DD_OK;
    }
}
