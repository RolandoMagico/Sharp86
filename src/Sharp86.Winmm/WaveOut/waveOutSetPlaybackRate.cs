using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Not supported by the emulated device (as on most real devices).</summary>
[Dll("winmm.dll")]
public static class waveOutSetPlaybackRate
{
    public static uint Call(uint h, uint value) => MMSYSERR_NOTSUPPORTED;
}
