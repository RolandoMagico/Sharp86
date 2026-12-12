using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Stub: no yield procedure.</summary>
[Dll("winmm.dll")]
public static class mciGetYieldProc
{
    public static uint Call(uint id, uint pData) => 0;
}
