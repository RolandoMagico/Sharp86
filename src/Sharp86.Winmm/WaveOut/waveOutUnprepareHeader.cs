using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Releases a prepared WAVEHDR.</summary>
[Dll("winmm.dll")]
public static class waveOutUnprepareHeader
{
    public static uint Call(uint h, uint hdr, uint size)
    {
        if (WaveOut(h) == null) return MMSYSERR_INVALHANDLE;
        uint flags = M.Read32(hdr + 16);
        if ((flags & WHDR_INQUEUE) != 0) return WAVERR_STILLPLAYING;
        M.Write32(hdr + 16, flags & ~WHDR_PREPARED);
        return MMSYSERR_NOERROR;
    }
}
