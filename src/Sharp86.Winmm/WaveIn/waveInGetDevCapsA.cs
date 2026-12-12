using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: there is no recording device.</summary>
[Dll("winmm.dll")]
public static class waveInGetDevCapsA
{
    public static uint Call(uint id, uint caps, uint size) => MMSYSERR_BADDEVICEID;
}
