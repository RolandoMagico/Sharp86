using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: no MIDI device can be open.</summary>
[Dll("winmm.dll")]
public static class midiDisconnect
{
    public static uint Call(uint hIn, uint hOut, uint reserved) => MMSYSERR_INVALHANDLE;
}
