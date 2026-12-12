using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: there is no mixer device.</summary>
[Dll("winmm.dll")]
public static class mixerClose
{
    public static uint Call(uint h) => MMSYSERR_INVALHANDLE;
}
