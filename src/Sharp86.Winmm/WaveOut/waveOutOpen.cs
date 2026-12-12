using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Opens the wave output device for a PCM or float format; the data goes to a host audio stream.</summary>
[Dll("winmm.dll")]
public static class waveOutOpen
{
    public static uint Call(uint phwo, uint id, uint pwfx, uint callback, uint instance, uint flags)
    {
        if (!Audio.HasOutputDevice || (id != 0 && id != WAVE_MAPPER)) return MMSYSERR_BADDEVICEID;
        var format = ReadFormat(pwfx);
        if (format == null) return WAVERR_BADFORMAT;
        if ((flags & WAVE_FORMAT_QUERY) != 0) return MMSYSERR_NOERROR;
        var stream = Audio.OpenStream(format.Value);
        if (stream == null) return WAVERR_BADFORMAT;
        stream.Volume = MasterVolume;
        var dev = new WaveOutDevice(stream, flags, callback, instance);
        dev.Handle = E.Handles.Add(dev);
        if (phwo != 0) M.Write32(phwo, dev.Handle);
        E.Async.Register(dev);
        Trace($"waveOutOpen: {format.Value} -> handle 0x{dev.Handle:X} ({E.Host.Name})");
        Notify(flags, callback, dev.Handle, WOM_OPEN, instance, 0, 0);
        return MMSYSERR_NOERROR;
    }
}
