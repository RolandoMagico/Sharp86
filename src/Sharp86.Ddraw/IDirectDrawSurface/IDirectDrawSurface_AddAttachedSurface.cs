using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Attaches a surface (e.g. a z-buffer).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "AddAttachedSurface"), ComMethod("IDirectDrawSurface2", "AddAttachedSurface"), ComMethod("IDirectDrawSurface3", "AddAttachedSurface"), ComMethod("IDirectDrawSurface4", "AddAttachedSurface"), ComMethod("IDirectDrawSurface7", "AddAttachedSurface")]
public static class IDirectDrawSurface_AddAttachedSurface
{
    public static uint Call(uint self, uint attach)
    {
        var s = Surf(self);
        var a = Surf(attach);
        if (s == null || a == null) return DDERR_INVALIDPARAMS;
        if (!s.Attached.Contains(a)) { s.Attached.Add(a); a.RefCount++; }
        return DD_OK;
    }
}
