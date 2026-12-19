using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>winmm.dll: PlaySound.</content>
public static partial class Winmm
{
    /// <summary>Common implementation of PlaySound and sndPlaySound.</summary>
    public static bool PlaySoundCore(uint psz, uint flags, bool wide)
    {
        if (psz == 0 || (flags & SND_PURGE) != 0)
        {
            Audio.StopSound();
            return true;
        }

        bool wait = (flags & SND_ASYNC) == 0, loop = (flags & SND_LOOP) != 0 && !wait;
        bool played = false;

        if ((flags & SND_ALIAS_ID) == SND_ALIAS_ID)
        {
            string alias = (char)(psz >> 8) switch
            {
                '*' => "SystemAsterisk",
                '?' => "SystemQuestion",
                'H' => "SystemHand",
                '!' => "SystemExclamation",
                'S' => "SystemStart",
                'E' => "SystemExit",
                _ => "SystemDefault",
            };
            played = Audio.PlaySystemSound(alias, wait);
        }
        else if ((flags & SND_RESOURCE) == SND_RESOURCE)
        {
            Trace("PlaySound(SND_RESOURCE): resources are not supported");
        }
        else if ((flags & SND_MEMORY) != 0)
        {
            if (M.Read32(psz) == FOURCC_RIFF)
            {
                uint size = Math.Min(M.Read32(psz + 4) + 8, 256u << 20);
                played = Audio.PlayWave(M.ReadBytes(psz, (int)size), loop, wait);
            }
        }
        else
        {
            string name = wide ? U(psz) : A(psz);
            if ((flags & SND_FILENAME) == 0)
            {
                played = Audio.PlaySystemSound(name, wait);
            }

            if (!played && (flags & SND_ALIAS) == 0)
            {
                string host = E.Paths.ToHost(name);
                if (!File.Exists(host) && !Path.HasExtension(host))
                {
                    host = E.Paths.ToHost(name + ".wav");
                }

                if (File.Exists(host))
                {
                    played = Audio.PlayWave(File.ReadAllBytes(host), loop, wait);
                }
                else
                {
                    Trace($"PlaySound(\"{name}\"): file not found ({host})");
                }
            }
        }

        if (!played && (flags & SND_NODEFAULT) == 0)
        {
            Audio.PlaySystemSound(".Default", wait);
        }

        return played;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Old name of PlaySoundA.</summary>
    [Export]
    public static bool PlaySound(uint sound, uint module, uint flags) => PlaySoundCore(sound, flags, false);

    /// <summary>Plays a WAV file, a WAV image in memory or a system sound (through the host).</summary>
    [Export]
    public static bool PlaySoundA(uint sound, uint module, uint flags) => PlaySoundCore(sound, flags, false);

    /// <summary>Plays a WAV file, a WAV image in memory or a system sound (through the host).</summary>
    [Export]
    public static bool PlaySoundW(uint sound, uint module, uint flags) => PlaySoundCore(sound, flags, true);

    /// <summary>Plays a WAV file, memory image or system sound (older interface).</summary>
    [Export]
    public static bool sndPlaySoundA(uint sound, uint flags) => PlaySoundCore(sound, flags & 0xFF, false);

    /// <summary>Plays a WAV file, memory image or system sound (older interface).</summary>
    [Export]
    public static bool sndPlaySoundW(uint sound, uint flags) => PlaySoundCore(sound, flags & 0xFF, true);
}
