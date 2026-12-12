using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: no MIDI device can be open.</summary>
[Dll("winmm.dll")]
public static class midiOutCacheDrumPatches
{
    public static uint Call(uint h, uint patch, uint keys, uint flags) => MMSYSERR_INVALHANDLE;
}
