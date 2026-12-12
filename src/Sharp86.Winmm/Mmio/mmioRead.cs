using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Reads bytes; returns the number read, 0 at the end of file, -1 on error.</summary>
[Dll("winmm.dll")]
public static class mmioRead
{
    public static int Call(uint h, uint buf, int count)
    {
        var f = Mmio(h);
        if (f == null || count < 0) return -1;
        var data = new byte[count];
        int n = f.Stream.Read(data, 0, count);
        M.Write(buf, data.AsSpan(0, n));
        return n;
    }
}
