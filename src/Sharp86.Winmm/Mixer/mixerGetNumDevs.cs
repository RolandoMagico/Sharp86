using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the number of mixer devices. Stub: none.</summary>
[Dll("winmm.dll")]
public static class mixerGetNumDevs
{
    public static uint Call() => 0;
}
