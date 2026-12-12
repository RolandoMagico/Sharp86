using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Converts a string into a four-character code.</summary>
[Dll("winmm.dll")]
public static class mmioStringToFOURCCW
{
    public static uint Call(uint s, uint flags) => StringToFourCC(U(s), flags);
}
