using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Breaks a playback loop (loops are expanded when written, so nothing to do).</summary>
[Dll("winmm.dll")]
public static class waveOutBreakLoop
{
    public static uint Call(uint h) => WaveOut(h) == null ? MMSYSERR_INVALHANDLE : MMSYSERR_NOERROR;
}
