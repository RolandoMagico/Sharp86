using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Moves the file position; returns the new position or -1.</summary>
[Dll("winmm.dll")]
public static class mmioSeek
{
    public static int Call(uint h, int offset, int origin)
    {
        var f = Mmio(h);
        if (f == null || origin is < 0 or > 2) return -1;
        try { return (int)f.Stream.Seek(offset, (SeekOrigin)origin); } catch (IOException) { return -1; }
    }
}
