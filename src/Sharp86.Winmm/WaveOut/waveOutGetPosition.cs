using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the playback position.</summary>
[Dll("winmm.dll")]
public static class waveOutGetPosition
{
    public static uint Call(uint h, uint pmmt, uint size)
    {
        var dev = WaveOut(h);
        if (dev == null) return MMSYSERR_INVALHANDLE;
        if (pmmt == 0 || size < 8) return MMSYSERR_INVALPARAM;
        WriteTime(pmmt, dev.Stream.PlayedBytes, dev.Stream.Format);
        return MMSYSERR_NOERROR;
    }
}
