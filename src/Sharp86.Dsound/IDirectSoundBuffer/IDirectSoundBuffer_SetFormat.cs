using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the format of the primary buffer (stored; mixing always runs at 44.1 kHz stereo).</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "SetFormat"), ComMethod("IDirectSoundBuffer8", "SetFormat")]
public static class IDirectSoundBuffer_SetFormat
{
    public static uint Call(uint self, uint pwfx)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        if (!b.IsPrimary) return DSERR_INVALIDCALL;
        var f = ReadFormat(pwfx);
        if (f == null) return DSERR_BADFORMAT;
        // The mixer always produces 44.1 kHz stereo; the primary format is only stored and reported
        b.Format = f.Value;
        b.Frequency = (uint)f.Value.SampleRate;
        Trace($"primary format set to {f.Value}");
        return DS_OK;
    }
}
