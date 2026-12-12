using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: no MIDI device can be open.</summary>
[Dll("winmm.dll")]
public static class midiOutCachePatches
{
    public static uint Call(uint h, uint bank, uint patches, uint flags) => MMSYSERR_INVALHANDLE;
}
