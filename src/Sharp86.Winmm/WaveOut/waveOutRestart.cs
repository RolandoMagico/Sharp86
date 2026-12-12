using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Resumes paused playback.</summary>
[Dll("winmm.dll")]
public static class waveOutRestart
{
    public static uint Call(uint h)
    {
        var dev = WaveOut(h);
        if (dev == null) return MMSYSERR_INVALHANDLE;
        dev.Stream.Resume();
        return MMSYSERR_NOERROR;
    }
}
