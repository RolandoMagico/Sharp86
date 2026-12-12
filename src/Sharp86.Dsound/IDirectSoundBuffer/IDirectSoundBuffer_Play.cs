using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Starts playback (once or looping); the mixer picks the buffer up immediately.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "Play"), ComMethod("IDirectSoundBuffer8", "Play")]
public static class IDirectSoundBuffer_Play
{
    public static uint Call(uint self, uint reserved, uint priority, uint flags)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        if (b.IsPrimary)
        {
            if ((flags & DSBPLAY_LOOPING) == 0) return DSERR_INVALIDPARAM;
            b.Playing = true;
            return DS_OK;
        }
        // A new run: events still scheduled for an earlier run must not affect it
        if (!b.Playing || b.Draining) b.Generation++;
        b.Draining = false;
        b.Looping = (flags & DSBPLAY_LOOPING) != 0;
        b.Playing = true;
        Mixer.Instance.Add(b);
        return DS_OK;
    }
}
