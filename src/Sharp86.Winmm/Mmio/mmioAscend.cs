using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Ascends out of a chunk (fixing up its size if it was created with mmioCreateChunk).</summary>
[Dll("winmm.dll")]
public static class mmioAscend
{
    public static uint Call(uint h, uint pck, uint flags)
    {
        var f = Mmio(h);
        if (f == null) return MMSYSERR_INVALHANDLE;
        var s = f.Stream;
        long dataOffset = M.Read32(pck + 12);
        uint size = M.Read32(pck + 4);
        if ((M.Read32(pck + 16) & MMIO_DIRTY) != 0)
        {
            // Chunk created with mmioCreateChunk: patch the real size into the header
            size = (uint)(s.Position - dataOffset);
            M.Write32(pck + 4, size);
            M.Write32(pck + 16, M.Read32(pck + 16) & ~MMIO_DIRTY);
            long here = s.Position;
            s.Position = dataOffset - 4;
            WriteU32(s, size);
            s.Position = here;
            if ((size & 1) != 0) s.WriteByte(0);
        }
        s.Position = dataOffset + size + (size & 1);
        return MMSYSERR_NOERROR;
    }
}
