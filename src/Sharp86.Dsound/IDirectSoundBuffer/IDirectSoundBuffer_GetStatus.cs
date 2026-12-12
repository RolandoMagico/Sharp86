using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns whether the buffer is playing and looping.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "GetStatus"), ComMethod("IDirectSoundBuffer8", "GetStatus")]
public static class IDirectSoundBuffer_GetStatus
{
    public static uint Call(uint self, uint pStatus)
    {
        var b = Buffer(self);
        if (b == null || pStatus == 0) return DSERR_INVALIDPARAM;
        uint status = DSBSTATUS_LOCSOFTWARE;
        if (b.Playing) status |= DSBSTATUS_PLAYING | (b.Looping ? DSBSTATUS_LOOPING : 0);
        M.Write32(pStatus, status);
        return DS_OK;
    }
}
