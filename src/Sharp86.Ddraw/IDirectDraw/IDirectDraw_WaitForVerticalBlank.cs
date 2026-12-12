using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Waits for the next vertical blank (60 Hz).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "WaitForVerticalBlank"), ComMethod("IDirectDraw2", "WaitForVerticalBlank"), ComMethod("IDirectDraw4", "WaitForVerticalBlank"), ComMethod("IDirectDraw7", "WaitForVerticalBlank")]
public static class IDirectDraw_WaitForVerticalBlank
{
    public static uint Call(uint self, uint flags, uint hEvent)
    {
        WaitVBlank();
        return DD_OK;
    }
}
