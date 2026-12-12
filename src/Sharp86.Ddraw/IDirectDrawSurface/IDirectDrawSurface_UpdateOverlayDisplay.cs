using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Redraws overlays (not supported).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "UpdateOverlayDisplay"), ComMethod("IDirectDrawSurface2", "UpdateOverlayDisplay"), ComMethod("IDirectDrawSurface3", "UpdateOverlayDisplay"), ComMethod("IDirectDrawSurface4", "UpdateOverlayDisplay"), ComMethod("IDirectDrawSurface7", "UpdateOverlayDisplay")]
public static class IDirectDrawSurface_UpdateOverlayDisplay
{
    public static uint Call(uint self, uint flags) => DDERR_UNSUPPORTED;
}
