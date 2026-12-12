using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the 3D processing mode. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "GetMode")]
public static class IDirectSound3DBuffer_GetMode
{
    public static uint Call(uint self, uint pMode)
    {
        var b = Buffer(self);
        if (b == null || pMode == 0) return DSERR_INVALIDPARAM;
        M.Write32(pMode, b.Mode);
        return DS_OK;
    }
}
