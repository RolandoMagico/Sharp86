using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Releases the DC from GetDC.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "ReleaseDC"), ComMethod("IDirectDrawSurface2", "ReleaseDC"), ComMethod("IDirectDrawSurface3", "ReleaseDC"), ComMethod("IDirectDrawSurface4", "ReleaseDC"), ComMethod("IDirectDrawSurface7", "ReleaseDC")]
public static class IDirectDrawSurface_ReleaseDC
{
    public static uint Call(uint self, uint hdc)
    {
        var s = Surf(self);
        if (s == null) return DDERR_INVALIDOBJECT;
        if (s.Dc == 0 || s.Dc != hdc) return DDERR_NODC;
        E.Handles.Close(s.Dc);
        s.Dc = 0;
        if (s.IsVisible) MarkDirty();
        return DD_OK;
    }
}
