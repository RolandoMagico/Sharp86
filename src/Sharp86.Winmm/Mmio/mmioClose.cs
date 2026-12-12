using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Closes an mmio file.</summary>
[Dll("winmm.dll")]
public static class mmioClose
{
    public static uint Call(uint h, uint flags)
    {
        var f = Mmio(h);
        if (f == null) return MMSYSERR_INVALHANDLE;
        if (f.MemoryBuffer != 0 && f.Writable) M.Write(f.MemoryBuffer, ((MemoryStream)f.Stream).ToArray());
        f.Stream.Dispose();
        E.Handles.Close(h);
        return MMSYSERR_NOERROR;
    }
}
