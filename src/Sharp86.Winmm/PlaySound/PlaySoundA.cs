using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Plays a WAV file, a WAV image in memory or a system sound (through the host).</summary>
[Dll("winmm.dll")]
public static class PlaySoundA
{
    public static bool Call(uint sound, uint module, uint flags) => PlaySoundCore(sound, flags, false);
}
