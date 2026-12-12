using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the play cursor (audible position) and write cursor (data already consumed by the mixer).</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "GetCurrentPosition"), ComMethod("IDirectSoundBuffer8", "GetCurrentPosition")]
public static class IDirectSoundBuffer_GetCurrentPosition
{
    public static uint Call(uint self, uint pPlay, uint pWrite)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        if (pPlay != 0) M.Write32(pPlay, b.PlayCursor);
        if (pWrite != 0) M.Write32(pWrite, b.WriteCursor);
        return DS_OK;
    }
}
