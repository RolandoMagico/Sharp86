using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the supported FOURCC formats (none).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "GetFourCCCodes"), ComMethod("IDirectDraw2", "GetFourCCCodes"), ComMethod("IDirectDraw4", "GetFourCCCodes"), ComMethod("IDirectDraw7", "GetFourCCCodes")]
public static class IDirectDraw_GetFourCCCodes
{
    public static uint Call(uint self, uint pCount, uint codes)
    {
        if (pCount != 0) M.Write32(pCount, 0);
        return DD_OK;
    }
}
