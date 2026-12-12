using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the capabilities of the wave output device.</summary>
[Dll("winmm.dll")]
public static class waveOutGetDevCapsA
{
    public static uint Call(uint id, uint caps, uint size)
    {
        if (id != 0 && id != WAVE_MAPPER && WaveOut(id) == null) return MMSYSERR_BADDEVICEID;
        WriteWaveOutCaps(caps, size, false);
        return MMSYSERR_NOERROR;
    }
}
