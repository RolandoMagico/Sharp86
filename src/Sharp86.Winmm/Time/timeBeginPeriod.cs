using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Requests a minimum timer resolution. The emulator always uses 1 ms, so this only validates the argument.</summary>
[Dll("winmm.dll")]
public static class timeBeginPeriod
{
    public static uint Call(uint period) => period == 0 ? TIMERR_NOCANDO : MMSYSERR_NOERROR;
}
