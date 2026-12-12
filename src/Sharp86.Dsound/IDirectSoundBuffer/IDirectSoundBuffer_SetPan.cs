using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the stereo pan (-10000 left … 10000 right).</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "SetPan"), ComMethod("IDirectSoundBuffer8", "SetPan")]
public static class IDirectSoundBuffer_SetPan
{
    public static uint Call(uint self, int pan)
    {
        var b = Buffer(self);
        if (b == null || pan < DSBPAN_LEFT || pan > DSBPAN_RIGHT) return DSERR_INVALIDPARAM;
        if ((b.Flags & DSBCAPS_CTRLPAN) == 0) return DSERR_CONTROLUNAVAIL;
        if (b.IsPrimary) Mixer.Instance.MasterPan = pan; else b.Pan = pan;
        return DS_OK;
    }
}
