using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the number of wave output devices (1 if the host offers audio output).</summary>
[Dll("winmm.dll")]
public static class waveOutGetNumDevs
{
    public static uint Call() => Audio.HasOutputDevice ? 1u : 0u;
}
