using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the playback sample rate.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "GetFrequency"), ComMethod("IDirectSoundBuffer8", "GetFrequency")]
public static class IDirectSoundBuffer_GetFrequency
{
    public static uint Call(uint self, uint pFrequency)
    {
        var b = Buffer(self);
        if (b == null || pFrequency == 0) return DSERR_INVALIDPARAM;
        if ((b.Flags & DSBCAPS_CTRLFREQUENCY) == 0) return DSERR_CONTROLUNAVAIL;
        M.Write32(pFrequency, b.Frequency);
        return DS_OK;
    }
}
