using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Queues a block of audio data; WOM_DONE is sent once the host has played it.</summary>
[Dll("winmm.dll")]
public static class waveOutWrite
{
    public static uint Call(uint h, uint hdr, uint size)
    {
        var dev = WaveOut(h);
        if (dev == null) return MMSYSERR_INVALHANDLE;
        uint flags = M.Read32(hdr + 16);
        if ((flags & WHDR_PREPARED) == 0) return WAVERR_UNPREPARED;
        if ((flags & WHDR_INQUEUE) != 0) return WAVERR_STILLPLAYING;
        var data = M.ReadBytes(M.Read32(hdr), (int)M.Read32(hdr + 4));
        // A single block with BEGINLOOP|ENDLOOP is repeated dwLoops times
        uint loops = (flags & (WHDR_BEGINLOOP | WHDR_ENDLOOP)) == (WHDR_BEGINLOOP | WHDR_ENDLOOP) ? Math.Clamp(M.Read32(hdr + 20), 1u, 1000u) : 1u;
        for (uint i = 0; i < loops; i++) dev.Stream.Submit(data);
        M.Write32(hdr + 16, (flags & ~WHDR_DONE) | WHDR_INQUEUE);
        dev.Pending.Enqueue((hdr, dev.Stream.SubmittedBytes));
        return MMSYSERR_NOERROR;
    }
}
