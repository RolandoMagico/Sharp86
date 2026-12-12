using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: no MCI device.</summary>
[Dll("winmm.dll")]
public static class mciSetYieldProc
{
    public static bool Call(uint id, uint proc, uint data) => false;
}
