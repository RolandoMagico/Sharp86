using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the volume in hundredths of a decibel (0 = full).</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "GetVolume"), ComMethod("IDirectSoundBuffer8", "GetVolume")]
public static class IDirectSoundBuffer_GetVolume
{
    public static uint Call(uint self, uint pVolume)
    {
        var b = Buffer(self);
        if (b == null || pVolume == 0) return DSERR_INVALIDPARAM;
        if ((b.Flags & DSBCAPS_CTRLVOLUME) == 0) return DSERR_CONTROLUNAVAIL;
        M.Write32(pVolume, (uint)(b.IsPrimary ? Mixer.Instance.MasterVolume : b.Volume));
        return DS_OK;
    }
}
