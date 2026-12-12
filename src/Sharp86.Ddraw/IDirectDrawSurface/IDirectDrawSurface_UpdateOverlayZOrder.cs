using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Changes the z-order of an overlay (not supported).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "UpdateOverlayZOrder"), ComMethod("IDirectDrawSurface2", "UpdateOverlayZOrder"), ComMethod("IDirectDrawSurface3", "UpdateOverlayZOrder"), ComMethod("IDirectDrawSurface4", "UpdateOverlayZOrder"), ComMethod("IDirectDrawSurface7", "UpdateOverlayZOrder")]
public static class IDirectDrawSurface_UpdateOverlayZOrder
{
    public static uint Call(uint self, uint flags, uint reference) => DDERR_UNSUPPORTED;
}
