using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the buffer flags and size.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "GetCaps"), ComMethod("IDirectSoundBuffer8", "GetCaps")]
public static class IDirectSoundBuffer_GetCaps
{
    public static uint Call(uint self, uint caps)
    {
        var b = Buffer(self);
        if (b == null || caps == 0 || M.Read32(caps) < 20) return DSERR_INVALIDPARAM;
        M.Write32(caps + 4, b.Flags);
        M.Write32(caps + 8, b.Size);
        M.Write32(caps + 12, 0);
        M.Write32(caps + 16, 0);
        return DS_OK;
    }
}
