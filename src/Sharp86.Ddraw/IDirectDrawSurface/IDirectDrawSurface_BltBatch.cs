using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Performs several blits (not supported by DirectDraw either).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "BltBatch"), ComMethod("IDirectDrawSurface2", "BltBatch"), ComMethod("IDirectDrawSurface3", "BltBatch"), ComMethod("IDirectDrawSurface4", "BltBatch"), ComMethod("IDirectDrawSurface7", "BltBatch")]
public static class IDirectDrawSurface_BltBatch
{
    public static uint Call(uint self, uint batch, uint count, uint flags) => DDERR_UNSUPPORTED;
}
