using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Moves an overlay (overlays are not supported).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "SetOverlayPosition"), ComMethod("IDirectDrawSurface2", "SetOverlayPosition"), ComMethod("IDirectDrawSurface3", "SetOverlayPosition"), ComMethod("IDirectDrawSurface4", "SetOverlayPosition"), ComMethod("IDirectDrawSurface7", "SetOverlayPosition")]
public static class IDirectDrawSurface_SetOverlayPosition
{
    public static uint Call(uint self, uint x, uint y) => DDERR_UNSUPPORTED;
}
