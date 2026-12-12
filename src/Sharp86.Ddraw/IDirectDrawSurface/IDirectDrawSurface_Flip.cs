using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Shows the next back buffer (rotates the flipping chain) and waits for the vertical blank.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "Flip"), ComMethod("IDirectDrawSurface2", "Flip"), ComMethod("IDirectDrawSurface3", "Flip"), ComMethod("IDirectDrawSurface4", "Flip"), ComMethod("IDirectDrawSurface7", "Flip")]
public static class IDirectDrawSurface_Flip
{
    public static uint Call(uint self, uint target, uint flags) => Surf(self) is { } s ? FlipCore(s, flags) : DDERR_INVALIDOBJECT;
}
