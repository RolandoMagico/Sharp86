using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the system time as MMTIME (TIME_MS).</summary>
[Dll("winmm.dll")]
public static class timeGetSystemTime
{
    public static uint Call(uint pmmt, uint size)
    {
        if (size < 8) return MMSYSERR_INVALPARAM;
        M.Write32(pmmt, TIME_MS);
        M.Write32(pmmt + 4, E.TickCount);
        return MMSYSERR_NOERROR;
    }
}
