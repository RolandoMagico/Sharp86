using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the number of auxiliary audio devices. Stub: none.</summary>
[Dll("winmm.dll")]
public static class auxGetNumDevs
{
    public static uint Call() => 0;
}
