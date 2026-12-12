using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Copies a rectangle without stretching or clipping (optionally with a colour key).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "BltFast"), ComMethod("IDirectDrawSurface2", "BltFast"), ComMethod("IDirectDrawSurface3", "BltFast"), ComMethod("IDirectDrawSurface4", "BltFast"), ComMethod("IDirectDrawSurface7", "BltFast")]
public static class IDirectDrawSurface_BltFast
{
    public static uint Call(uint self, uint x, uint y, uint src, uint srcRect, uint trans)
    {
        var d = Surf(self);
        var s = Surf(src);
        if (d == null || s == null) return DDERR_INVALIDPARAMS;
        var sr = Rect(srcRect) ?? new G.GdiRect(0, 0, s.Width, s.Height);
        var dr = new G.GdiRect((int)x, (int)y, (int)x + sr.Width, (int)y + sr.Height);
        return BltCore(d, dr, s, sr, trans, 0, fast: true);
    }
}
