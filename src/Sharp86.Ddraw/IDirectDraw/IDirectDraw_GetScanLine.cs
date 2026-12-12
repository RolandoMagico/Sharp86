using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the scan line being drawn (derived from the time).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "GetScanLine"), ComMethod("IDirectDraw2", "GetScanLine"), ComMethod("IDirectDraw4", "GetScanLine"), ComMethod("IDirectDraw7", "GetScanLine")]
public static class IDirectDraw_GetScanLine
{
    public static uint Call(uint self, uint pLine)
    {
        if (pLine != 0) M.Write32(pLine, (uint)(Environment.TickCount64 % 17 * U32.ScreenHeight / 17));
        return DD_OK;
    }
}
