using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Lets the surface use memory provided by the program.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface4", "SetSurfaceDesc"), ComMethod("IDirectDrawSurface7", "SetSurfaceDesc")]
public static class IDirectDrawSurface_SetSurfaceDesc
{
    public static uint Call(uint self, uint desc, uint flags)
    {
        var s = Surf(self);
        if (s == null || desc == 0) return DDERR_INVALIDPARAMS;
        uint f = M.Read32(desc + 4);
        if ((f & DDSD_LPSURFACE) == 0) return DDERR_INVALIDPARAMS;
        s.FreeMemory();
        s.Memory = M.Read32(desc + 36);
        s.OwnsMemory = false;
        if ((f & DDSD_WIDTH) != 0) s.Width = (int)M.Read32(desc + 12);
        if ((f & DDSD_HEIGHT) != 0) s.Height = (int)M.Read32(desc + 8);
        s.Pitch = (f & DDSD_PITCH) != 0 ? (int)M.Read32(desc + 16) : (s.Width * (s.Bpp / 8) + 3) & ~3;
        return DD_OK;
    }
}
