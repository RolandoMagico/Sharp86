using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Duplicates a surface (not supported).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "DuplicateSurface"), ComMethod("IDirectDraw2", "DuplicateSurface"), ComMethod("IDirectDraw4", "DuplicateSurface"), ComMethod("IDirectDraw7", "DuplicateSurface")]
public static class IDirectDraw_DuplicateSurface
{
    public static uint Call(uint self, uint src, uint ppDup)
    {
        if (ppDup != 0) M.Write32(ppDup, 0);
        return DDERR_UNSUPPORTED;
    }
}
