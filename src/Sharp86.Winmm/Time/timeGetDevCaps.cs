using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the timer resolution range (1 ms … 1000 s).</summary>
[Dll("winmm.dll")]
public static class timeGetDevCaps
{
    public static uint Call(uint ptc, uint size)
    {
        if (size < 8) return TIMERR_NOCANDO;
        M.Write32(ptc, 1);          // wPeriodMin
        M.Write32(ptc + 4, 1000000); // wPeriodMax
        return MMSYSERR_NOERROR;
    }
}
