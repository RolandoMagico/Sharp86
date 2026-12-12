using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stops playback and returns all queued buffers (marked done).</summary>
[Dll("winmm.dll")]
public static class waveOutReset
{
    public static uint Call(uint h)
    {
        var dev = WaveOut(h);
        if (dev == null) return MMSYSERR_INVALHANDLE;
        dev.Stream.Reset();
        while (dev.Pending.Count > 0) dev.Complete(dev.Pending.Dequeue().header);
        return MMSYSERR_NOERROR;
    }
}
