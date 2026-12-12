using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Attaches a palette (to an 8-bit surface; for the primary surface it becomes the display palette).</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "SetPalette"), ComMethod("IDirectDrawSurface2", "SetPalette"), ComMethod("IDirectDrawSurface3", "SetPalette"), ComMethod("IDirectDrawSurface4", "SetPalette"), ComMethod("IDirectDrawSurface7", "SetPalette")]
public static class IDirectDrawSurface_SetPalette
{
    public static uint Call(uint self, uint palette)
    {
        var s = Surf(self);
        if (s == null) return DDERR_INVALIDOBJECT;
        var p = palette == 0 ? null : Pal(palette);
        if (p != null) p.RefCount++;
        s.Palette = p;
        if (s.ChainFront != null) for (var b = s.Next; b != null && b != s; b = b.Next) b.Palette = p;
        if (s.IsVisible) MarkDirty();
        return DD_OK;
    }
}
