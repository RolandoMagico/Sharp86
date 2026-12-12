using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the amount of video memory (256 MB, 200 MB free).</summary>
[Dll(Dll), ComMethod("IDirectDraw2", "GetAvailableVidMem"), ComMethod("IDirectDraw4", "GetAvailableVidMem"), ComMethod("IDirectDraw7", "GetAvailableVidMem")]
public static class IDirectDraw_GetAvailableVidMem
{
    public static uint Call(uint self, uint caps, uint pTotal, uint pFree)
    {
        if (pTotal != 0) M.Write32(pTotal, 256u << 20);
        if (pFree != 0) M.Write32(pFree, 200u << 20);
        return DD_OK;
    }
}
