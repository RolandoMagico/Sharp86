using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the stereo pan (-10000 left … 10000 right).</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "GetPan"), ComMethod("IDirectSoundBuffer8", "GetPan")]
public static class IDirectSoundBuffer_GetPan
{
    public static uint Call(uint self, uint pPan)
    {
        var b = Buffer(self);
        if (b == null || pPan == 0) return DSERR_INVALIDPARAM;
        if ((b.Flags & DSBCAPS_CTRLPAN) == 0) return DSERR_CONTROLUNAVAIL;
        M.Write32(pPan, (uint)(b.IsPrimary ? Mixer.Instance.MasterPan : b.Pan));
        return DS_OK;
    }
}
