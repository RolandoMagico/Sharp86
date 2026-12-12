using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the refresh rate (60 Hz).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "GetMonitorFrequency"), ComMethod("IDirectDraw2", "GetMonitorFrequency"), ComMethod("IDirectDraw4", "GetMonitorFrequency"), ComMethod("IDirectDraw7", "GetMonitorFrequency")]
public static class IDirectDraw_GetMonitorFrequency
{
    public static uint Call(uint self, uint pFreq)
    {
        if (pFreq != 0) M.Write32(pFreq, 60);
        return DD_OK;
    }
}
