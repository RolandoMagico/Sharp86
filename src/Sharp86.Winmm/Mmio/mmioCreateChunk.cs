using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Creates a chunk (or RIFF form / LIST) at the current position.</summary>
[Dll("winmm.dll")]
public static class mmioCreateChunk
{
    public static uint Call(uint h, uint pck, uint flags)
    {
        var f = Mmio(h);
        if (f == null) return MMSYSERR_INVALHANDLE;
        if (!f.Stream.CanWrite) return MMIOERR_CANNOTWRITE;
        var s = f.Stream;
        uint id = (flags & MMIO_CREATERIFF) != 0 ? FOURCC_RIFF : (flags & MMIO_CREATELIST) != 0 ? FOURCC_LIST : M.Read32(pck);
        WriteU32(s, id);
        WriteU32(s, M.Read32(pck + 4));
        M.Write32(pck, id);
        M.Write32(pck + 12, (uint)s.Position);
        M.Write32(pck + 16, MMIO_DIRTY);
        if (id == FOURCC_RIFF || id == FOURCC_LIST) WriteU32(s, M.Read32(pck + 8));
        return MMSYSERR_NOERROR;
    }
}
