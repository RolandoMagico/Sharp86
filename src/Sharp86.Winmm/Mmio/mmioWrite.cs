using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Writes bytes; returns the number written or -1.</summary>
[Dll("winmm.dll")]
public static class mmioWrite
{
    public static int Call(uint h, uint buf, int count)
    {
        var f = Mmio(h);
        if (f == null || count < 0 || !f.Stream.CanWrite) return -1;
        f.Stream.Write(M.ReadBytes(buf, count));
        return count;
    }
}
