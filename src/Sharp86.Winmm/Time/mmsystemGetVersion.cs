using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the version of the multimedia system (3.10).</summary>
[Dll("winmm.dll")]
public static class mmsystemGetVersion
{
    public static uint Call() => 0x030A;
}
