using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: there is no auxiliary audio device.</summary>
[Dll("winmm.dll")]
public static class auxOutMessage
{
    public static uint Call(uint id, uint msg, uint p1, uint p2) => MMSYSERR_BADDEVICEID;
}
