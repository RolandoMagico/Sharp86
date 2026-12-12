using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the volume (-10000 … 0 hundredths of a decibel); on the primary buffer it is the master volume.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "SetVolume"), ComMethod("IDirectSoundBuffer8", "SetVolume")]
public static class IDirectSoundBuffer_SetVolume
{
    public static uint Call(uint self, int volume)
    {
        var b = Buffer(self);
        if (b == null || volume < DSBVOLUME_MIN || volume > DSBVOLUME_MAX) return DSERR_INVALIDPARAM;
        if ((b.Flags & DSBCAPS_CTRLVOLUME) == 0) return DSERR_CONTROLUNAVAIL;
        if (b.IsPrimary) Mixer.Instance.MasterVolume = volume; else b.Volume = volume;
        return DS_OK;
    }
}
