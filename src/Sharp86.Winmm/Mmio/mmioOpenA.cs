using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Opens a file (or memory buffer) for buffered RIFF I/O.</summary>
[Dll("winmm.dll")]
public static class mmioOpenA
{
    public static uint Call(uint name, uint info, uint flags) => MmioOpenCore(name == 0 ? null : A(name), info, flags, name, false);
}
