using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Prepares a WAVEHDR for playback.</summary>
[Dll("winmm.dll")]
public static class waveOutPrepareHeader
{
    public static uint Call(uint h, uint hdr, uint size)
    {
        if (WaveOut(h) == null) return MMSYSERR_INVALHANDLE;
        if (hdr == 0 || size < 32) return MMSYSERR_INVALPARAM;
        M.Write32(hdr + 16, (M.Read32(hdr + 16) & ~WHDR_DONE) | WHDR_PREPARED);
        return MMSYSERR_NOERROR;
    }
}
