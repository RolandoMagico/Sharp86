using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Reports whether a flip is possible / finished (always).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetFlipStatus"), ComMethod("IDirectDrawSurface2", "GetFlipStatus"), ComMethod("IDirectDrawSurface3", "GetFlipStatus"), ComMethod("IDirectDrawSurface4", "GetFlipStatus"), ComMethod("IDirectDrawSurface7", "GetFlipStatus")]
public static class IDirectDrawSurface_GetFlipStatus
{
    public static uint Call(uint self, uint flags) => DD_OK;
}
