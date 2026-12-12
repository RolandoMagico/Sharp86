using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: there is no mixer device.</summary>
[Dll("winmm.dll")]
public static class mixerGetControlDetailsA
{
    public static uint Call(uint h, uint pmcd, uint flags) => MMSYSERR_INVALHANDLE;
}
