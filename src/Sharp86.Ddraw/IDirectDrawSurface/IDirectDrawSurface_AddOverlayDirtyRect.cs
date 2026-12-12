using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Marks an overlay rectangle as changed (overlays are not supported).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "AddOverlayDirtyRect"), ComMethod("IDirectDrawSurface2", "AddOverlayDirtyRect"), ComMethod("IDirectDrawSurface3", "AddOverlayDirtyRect"), ComMethod("IDirectDrawSurface4", "AddOverlayDirtyRect"), ComMethod("IDirectDrawSurface7", "AddOverlayDirtyRect")]
public static class IDirectDrawSurface_AddOverlayDirtyRect
{
    public static uint Call(uint self, uint rect) => DDERR_UNSUPPORTED;
}
