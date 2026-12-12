using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the volume (low word left, high word right).</summary>
[Dll("winmm.dll")]
public static class waveOutGetVolume
{
    public static uint Call(uint h, uint pVolume)
    {
        if (pVolume == 0) return MMSYSERR_INVALPARAM;
        var dev = WaveOut(h);
        M.Write32(pVolume, EncodeVolume(dev?.Stream.Volume ?? MasterVolume));
        return MMSYSERR_NOERROR;
    }
}
