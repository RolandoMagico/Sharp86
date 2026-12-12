using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Closes the wave output device (fails while buffers are still queued).</summary>
[Dll("winmm.dll")]
public static class waveOutClose
{
    public static uint Call(uint h)
    {
        var dev = WaveOut(h);
        if (dev == null) return MMSYSERR_INVALHANDLE;
        if (dev.Pending.Count > 0) return WAVERR_STILLPLAYING;
        E.Async.Unregister(dev);
        dev.Stream.Dispose();
        Notify(dev.Flags, dev.Callback, h, WOM_CLOSE, dev.Instance, 0, 0);
        E.Handles.Close(h);
        return MMSYSERR_NOERROR;
    }
}
