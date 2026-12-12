using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: no recording device can be open.</summary>
[Dll("winmm.dll")]
public static class waveInMessage
{
    public static uint Call(uint h, uint msg, uint p1, uint p2) => MMSYSERR_INVALHANDLE;
}
