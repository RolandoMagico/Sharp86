using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Returns the description of a waveOut error code.</summary>
[Dll("winmm.dll")]
public static class waveOutGetErrorTextA
{
    public static uint Call(uint error, uint text, uint size) => ErrorTextOut(error, text, size, false);
}
