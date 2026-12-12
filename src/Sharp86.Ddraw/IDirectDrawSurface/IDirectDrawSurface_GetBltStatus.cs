using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Reports whether a blit is possible / finished (always).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetBltStatus"), ComMethod("IDirectDrawSurface2", "GetBltStatus"), ComMethod("IDirectDrawSurface3", "GetBltStatus"), ComMethod("IDirectDrawSurface4", "GetBltStatus"), ComMethod("IDirectDrawSurface7", "GetBltStatus")]
public static class IDirectDrawSurface_GetBltStatus
{
    public static uint Call(uint self, uint flags) => DD_OK;
}
