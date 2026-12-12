using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Opens a mixer. Stub: there is none.</summary>
[Dll("winmm.dll")]
public static class mixerOpen
{
    public static uint Call(uint phmx, uint id, uint callback, uint instance, uint flags) => MMSYSERR_BADDEVICEID;
}
