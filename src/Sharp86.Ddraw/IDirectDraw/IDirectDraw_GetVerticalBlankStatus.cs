using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Reports whether the display is in the vertical blank.</summary>
[Dll(Dll), ComMethod("IDirectDraw", "GetVerticalBlankStatus"), ComMethod("IDirectDraw2", "GetVerticalBlankStatus"), ComMethod("IDirectDraw4", "GetVerticalBlankStatus"), ComMethod("IDirectDraw7", "GetVerticalBlankStatus")]
public static class IDirectDraw_GetVerticalBlankStatus
{
    public static uint Call(uint self, uint pIsInVB)
    {
        if (pIsInVB != 0) M.Write32(pIsInVB, Environment.TickCount64 % 17 == 0 ? 1u : 0u);
        return DD_OK;
    }
}
