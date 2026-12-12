using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Changes the playback sample rate (pitch); 0 restores the original rate.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "SetFrequency"), ComMethod("IDirectSoundBuffer8", "SetFrequency")]
public static class IDirectSoundBuffer_SetFrequency
{
    public static uint Call(uint self, uint frequency)
    {
        var b = Buffer(self);
        if (b == null || b.IsPrimary) return DSERR_INVALIDCALL;
        if ((b.Flags & DSBCAPS_CTRLFREQUENCY) == 0) return DSERR_CONTROLUNAVAIL;
        if (frequency == 0) frequency = (uint)b.Format.SampleRate;   // DSBFREQUENCY_ORIGINAL
        if (frequency < DSBFREQUENCY_MIN || frequency > DSBFREQUENCY_MAX) return DSERR_INVALIDPARAM;
        b.Frequency = frequency;
        return DS_OK;
    }
}
