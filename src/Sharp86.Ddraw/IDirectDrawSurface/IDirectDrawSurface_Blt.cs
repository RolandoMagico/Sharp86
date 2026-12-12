using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Copies (stretching if needed) or fills a rectangle; honours colour keys and the clipper.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "Blt"), ComMethod("IDirectDrawSurface2", "Blt"), ComMethod("IDirectDrawSurface3", "Blt"), ComMethod("IDirectDrawSurface4", "Blt"), ComMethod("IDirectDrawSurface7", "Blt")]
public static class IDirectDrawSurface_Blt
{
    public static uint Call(uint self, uint destRect, uint src, uint srcRect, uint flags, uint fx)
    {
        var d = Surf(self);
        if (d == null) return DDERR_INVALIDOBJECT;
        return BltCore(d, Rect(destRect), src != 0 ? Surf(src) : null, Rect(srcRect), flags, fx, fast: false);
    }
}
