using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Cancels a multimedia timer.</summary>
[Dll("winmm.dll")]
public static class timeKillEvent
{
    public static uint Call(uint id) => Timers.Timers.Remove(id) ? MMSYSERR_NOERROR : MMSYSERR_INVALPARAM;
}
