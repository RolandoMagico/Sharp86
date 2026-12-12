using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Plays a WAV file, memory image or system sound (older interface).</summary>
[Dll("winmm.dll")]
public static class sndPlaySoundA
{
    public static bool Call(uint sound, uint flags) => PlaySoundCore(sound, flags & 0xFF, false);
}
