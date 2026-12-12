using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Ends a timeBeginPeriod request.</summary>
[Dll("winmm.dll")]
public static class timeEndPeriod
{
    public static uint Call(uint period) => period == 0 ? TIMERR_NOCANDO : MMSYSERR_NOERROR;
}
