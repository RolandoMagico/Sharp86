using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Moves the play position (in bytes).</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "SetCurrentPosition"), ComMethod("IDirectSoundBuffer8", "SetCurrentPosition")]
public static class IDirectSoundBuffer_SetCurrentPosition
{
    public static uint Call(uint self, uint position)
    {
        var b = Buffer(self);
        if (b == null || b.IsPrimary) return DSERR_INVALIDCALL;
        if (position >= b.Size) return DSERR_INVALIDPARAM;
        b.Position = position / (uint)b.Format.BlockAlign;
        return DS_OK;
    }
}
