using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Descends into a RIFF chunk, optionally searching for a chunk/RIFF form/LIST of a given type.</summary>
[Dll("winmm.dll")]
public static class mmioDescend
{
    public static uint Call(uint h, uint pck, uint pckParent, uint flags)
    {
        var f = Mmio(h);
        if (f == null) return MMSYSERR_INVALHANDLE;
        var s = f.Stream;
        long end = pckParent != 0 ? M.Read32(pckParent + 12) + (long)M.Read32(pckParent + 4) : s.Length;
        uint wantId = M.Read32(pck), wantType = M.Read32(pck + 8);
        try
        {
            while (s.Position + 8 <= end)
            {
                long start = s.Position;
                uint id = ReadU32(s), size = ReadU32(s);
                long dataOffset = start + 8;
                bool container = id == FOURCC_RIFF || id == FOURCC_LIST;
                uint type = container && dataOffset + 4 <= end ? ReadU32(s) : 0;
                bool match = (flags & (MMIO_FINDCHUNK | MMIO_FINDRIFF | MMIO_FINDLIST)) switch
                {
                    MMIO_FINDCHUNK => id == wantId,
                    MMIO_FINDRIFF => id == FOURCC_RIFF && (wantType == 0 || type == wantType),
                    MMIO_FINDLIST => id == FOURCC_LIST && (wantType == 0 || type == wantType),
                    _ => true,
                };
                if (match)
                {
                    M.Write32(pck, id); M.Write32(pck + 4, size); M.Write32(pck + 8, type);
                    M.Write32(pck + 12, (uint)dataOffset); M.Write32(pck + 16, 0);
                    s.Position = container ? dataOffset + 4 : dataOffset;
                    return MMSYSERR_NOERROR;
                }
                s.Position = dataOffset + size + (size & 1);
            }
        }
        catch (EndOfStreamException) { }
        return MMIOERR_CHUNKNOTFOUND;
    }
}
