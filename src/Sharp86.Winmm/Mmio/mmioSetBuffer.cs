using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Changes the I/O buffer (ignored, I/O is unbuffered).</summary>
[Dll("winmm.dll")]
public static class mmioSetBuffer
{
    public static uint Call(uint h, uint buf, uint size, uint flags) => Mmio(h) == null ? MMSYSERR_INVALHANDLE : MMSYSERR_NOERROR;
}
