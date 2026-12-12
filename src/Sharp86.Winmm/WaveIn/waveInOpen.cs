using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Opens a recording device. Stub: there is none.</summary>
[Dll("winmm.dll")]
public static class waveInOpen
{
    public static uint Call(uint phwi, uint id, uint pwfx, uint callback, uint instance, uint flags) => MMSYSERR_BADDEVICEID;
}
