using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Notifies the driver about a configuration change.</summary>
[Dll("winmm.dll")]
public static class joyConfigChanged
{
    public static uint Call(uint flags) => MMSYSERR_NOERROR;
}
