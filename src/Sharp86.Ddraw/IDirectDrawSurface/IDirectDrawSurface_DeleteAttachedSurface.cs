using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Detaches a surface.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "DeleteAttachedSurface"), ComMethod("IDirectDrawSurface2", "DeleteAttachedSurface"), ComMethod("IDirectDrawSurface3", "DeleteAttachedSurface"), ComMethod("IDirectDrawSurface4", "DeleteAttachedSurface"), ComMethod("IDirectDrawSurface7", "DeleteAttachedSurface")]
public static class IDirectDrawSurface_DeleteAttachedSurface
{
    public static uint Call(uint self, uint flags, uint attach)
    {
        var s = Surf(self);
        if (s == null) return DDERR_INVALIDOBJECT;
        if (attach == 0) s.Attached.Clear(); else if (Surf(attach) is { } a) s.Attached.Remove(a);
        return DD_OK;
    }
}
