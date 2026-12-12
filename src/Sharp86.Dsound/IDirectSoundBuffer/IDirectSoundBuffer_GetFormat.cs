using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the WAVEFORMATEX of the buffer.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "GetFormat"), ComMethod("IDirectSoundBuffer8", "GetFormat")]
public static class IDirectSoundBuffer_GetFormat
{
    public static uint Call(uint self, uint pwfx, uint size, uint pWritten)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        if (pwfx == 0) { if (pWritten == 0) return DSERR_INVALIDPARAM; M.Write32(pWritten, 18); return DS_OK; }
        if (size < 16) return DSERR_INVALIDPARAM;
        WriteFormat(pwfx, b.Format);
        if (pWritten != 0) M.Write32(pWritten, Math.Min(size, 18u));
        return DS_OK;
    }
}
