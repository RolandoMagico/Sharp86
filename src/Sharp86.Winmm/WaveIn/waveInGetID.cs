using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: no recording device can be open.</summary>
[Dll("winmm.dll")]
public static class waveInGetID
{
    public static uint Call(uint h, uint pId) => MMSYSERR_INVALHANDLE;
}
