using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the position of an overlay (overlays are not supported).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetOverlayPosition"), ComMethod("IDirectDrawSurface2", "GetOverlayPosition"), ComMethod("IDirectDrawSurface3", "GetOverlayPosition"), ComMethod("IDirectDrawSurface4", "GetOverlayPosition"), ComMethod("IDirectDrawSurface7", "GetOverlayPosition")]
public static class IDirectDrawSurface_GetOverlayPosition
{
    public static uint Call(uint self, uint pX, uint pY) => DDERR_UNSUPPORTED;
}
