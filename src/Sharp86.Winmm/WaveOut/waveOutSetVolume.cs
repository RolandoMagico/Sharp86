using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Sets the volume of a device handle, or the master volume for device ID 0.</summary>
[Dll("winmm.dll")]
public static class waveOutSetVolume
{
    public static uint Call(uint h, uint volume)
    {
        var v = DecodeVolume(volume);
        var dev = WaveOut(h);
        if (dev != null) dev.Stream.Volume = v; else MasterVolume = v;
        return MMSYSERR_NOERROR;
    }
}
