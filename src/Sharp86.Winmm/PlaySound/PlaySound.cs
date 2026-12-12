using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Old name of PlaySoundA.</summary>
[Dll("winmm.dll")]
public static class PlaySound
{
    public static bool Call(uint sound, uint module, uint flags) => PlaySoundCore(sound, flags, false);
}
