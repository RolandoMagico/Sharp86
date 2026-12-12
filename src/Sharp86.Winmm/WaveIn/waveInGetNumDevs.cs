using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the number of wave input devices. Stub: there is no recording device.</summary>
[Dll("winmm.dll")]
public static class waveInGetNumDevs
{
    public static uint Call() => 0;
}
