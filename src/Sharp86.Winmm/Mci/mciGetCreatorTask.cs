using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: no MCI device.</summary>
[Dll("winmm.dll")]
public static class mciGetCreatorTask
{
    public static uint Call(uint id) => 0;
}
