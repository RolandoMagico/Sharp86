using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Unlocks system memory pages.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface2", "PageUnlock"), ComMethod("IDirectDrawSurface3", "PageUnlock"), ComMethod("IDirectDrawSurface4", "PageUnlock"), ComMethod("IDirectDrawSurface7", "PageUnlock")]
public static class IDirectDrawSurface_PageUnlock
{
    public static uint Call(uint self, uint flags) => DD_OK;
}
