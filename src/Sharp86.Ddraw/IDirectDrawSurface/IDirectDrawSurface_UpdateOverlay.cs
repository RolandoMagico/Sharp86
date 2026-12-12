using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Positions an overlay (overlays are not supported).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "UpdateOverlay"), ComMethod("IDirectDrawSurface2", "UpdateOverlay"), ComMethod("IDirectDrawSurface3", "UpdateOverlay"), ComMethod("IDirectDrawSurface4", "UpdateOverlay"), ComMethod("IDirectDrawSurface7", "UpdateOverlay")]
public static class IDirectDrawSurface_UpdateOverlay
{
    public static uint Call(uint self, uint srcRect, uint dest, uint destRect, uint flags, uint fx) => DDERR_UNSUPPORTED;
}
