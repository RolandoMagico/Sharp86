using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Enumerates overlays (none).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "EnumOverlayZOrders"), ComMethod("IDirectDrawSurface2", "EnumOverlayZOrders"), ComMethod("IDirectDrawSurface3", "EnumOverlayZOrders"), ComMethod("IDirectDrawSurface4", "EnumOverlayZOrders"), ComMethod("IDirectDrawSurface7", "EnumOverlayZOrders")]
public static class IDirectDrawSurface_EnumOverlayZOrders
{
    public static uint Call(uint self, uint flags, uint context, uint callback) => DD_OK;
}
