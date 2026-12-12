using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Writes buffered data to disk.</summary>
[Dll("winmm.dll")]
public static class mmioFlush
{
    public static uint Call(uint h, uint flags)
    {
        var f = Mmio(h);
        if (f == null) return MMSYSERR_INVALHANDLE;
        f.Stream.Flush();
        return MMSYSERR_NOERROR;
    }
}
