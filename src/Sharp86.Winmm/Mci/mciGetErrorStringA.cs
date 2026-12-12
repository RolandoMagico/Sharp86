using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the description of an MCI error code.</summary>
[Dll("winmm.dll")]
public static class mciGetErrorStringA
{
    public static bool Call(uint error, uint text, uint size) => ErrorTextOut(error, text, size, false) == MMSYSERR_NOERROR;
}
