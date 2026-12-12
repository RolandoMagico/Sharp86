using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Locks system memory pages for DMA (nothing to do).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface2", "PageLock"), ComMethod("IDirectDrawSurface3", "PageLock"), ComMethod("IDirectDrawSurface4", "PageLock"), ComMethod("IDirectDrawSurface7", "PageLock")]
public static class IDirectDrawSurface_PageLock
{
    public static uint Call(uint self, uint flags) => DD_OK;
}
