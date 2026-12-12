using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the system time in milliseconds (same clock as GetTickCount, 1 ms resolution).</summary>
[Dll("winmm.dll")]
public static class timeGetTime
{
    public static uint Call() => E.TickCount;
}
