using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the surface of a DC (only DCs from GetDC of a surface; not tracked).</summary>
[Dll(Dll), ComMethod("IDirectDraw4", "GetSurfaceFromDC"), ComMethod("IDirectDraw7", "GetSurfaceFromDC")]
public static class IDirectDraw_GetSurfaceFromDC
{
    public static uint Call(uint self, uint hdc, uint ppSurface)
    {
        if (ppSurface != 0) M.Write32(ppSurface, 0);
        return DDERR_NOTFOUND;
    }
}
