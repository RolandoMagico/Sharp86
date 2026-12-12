using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the attached palette.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface", "GetPalette"), ComMethod("IDirectDrawSurface2", "GetPalette"), ComMethod("IDirectDrawSurface3", "GetPalette"), ComMethod("IDirectDrawSurface4", "GetPalette"), ComMethod("IDirectDrawSurface7", "GetPalette")]
public static class IDirectDrawSurface_GetPalette
{
    public static uint Call(uint self, uint ppPalette)
    {
        var s = Surf(self);
        if (s?.Palette == null) { if (ppPalette != 0) M.Write32(ppPalette, 0); return DDERR_NOPALETTEATTACHED; }
        s.Palette.RefCount++;
        M.Write32(ppPalette, E.Com.Expose(s.Palette, "IDirectDrawPalette"));
        return DD_OK;
    }
}
