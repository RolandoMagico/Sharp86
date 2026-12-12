using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: there is no auxiliary audio device.</summary>
[Dll("winmm.dll")]
public static class auxSetVolume
{
    public static uint Call(uint id, uint volume) => MMSYSERR_BADDEVICEID;
}
