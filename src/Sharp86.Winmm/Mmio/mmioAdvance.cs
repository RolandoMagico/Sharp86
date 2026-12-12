using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Direct buffer access. Not supported: the file is unbuffered.</summary>
[Dll("winmm.dll")]
public static class mmioAdvance
{
    public static uint Call(uint h, uint info, uint flags) => Mmio(h) == null ? MMSYSERR_INVALHANDLE : MMIOERR_UNBUFFERED;
}
