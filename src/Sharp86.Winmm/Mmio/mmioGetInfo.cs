using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns MMIOINFO. Direct buffer access is not supported (no I/O buffer is exposed).</summary>
[Dll("winmm.dll")]
public static class mmioGetInfo
{
    public static uint Call(uint h, uint info, uint flags)
    {
        var f = Mmio(h);
        if (f == null) return MMSYSERR_INVALHANDLE;
        M.Fill(info, 0, 72);
        M.Write32(info + 44, (uint)f.Stream.Position); // lDiskOffset
        M.Write32(info + 68, h);                       // hmmio
        return MMSYSERR_NOERROR;
    }
}
