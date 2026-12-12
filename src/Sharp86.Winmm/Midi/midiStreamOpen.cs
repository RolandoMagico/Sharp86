using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Opens a MIDI stream. Stub: there is no MIDI device.</summary>
[Dll("winmm.dll")]
public static class midiStreamOpen
{
    public static uint Call(uint phms, uint pId, uint cMidi, uint callback, uint instance, uint flags) => MMSYSERR_BADDEVICEID;
}
