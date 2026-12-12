using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Updates MMIOINFO after direct buffer access (nothing to do).</summary>
[Dll("winmm.dll")]
public static class mmioSetInfo
{
    public static uint Call(uint h, uint info, uint flags) => Mmio(h) == null ? MMSYSERR_INVALHANDLE : MMSYSERR_NOERROR;
}
