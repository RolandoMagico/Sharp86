using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the surface GDI draws on (the primary surface).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "GetGDISurface"), ComMethod("IDirectDraw2", "GetGDISurface"), ComMethod("IDirectDraw4", "GetGDISurface"), ComMethod("IDirectDraw7", "GetGDISurface")]
public static class IDirectDraw_GetGDISurface
{
    public static uint Call(uint self, uint ppSurface)
    {
        var dd = Draw(self);
        if (ppSurface == 0) return DDERR_INVALIDPARAMS;
        if (dd?.Primary == null) { M.Write32(ppSurface, 0); return DDERR_NOTFOUND; }
        M.Write32(ppSurface, Expose(dd.Primary, VersionOf(self) >= 4 ? VersionOf(self) : 1));
        return DD_OK;
    }
}
