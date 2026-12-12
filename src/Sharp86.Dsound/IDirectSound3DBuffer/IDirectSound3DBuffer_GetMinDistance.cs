using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the minimum distance. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "GetMinDistance")]
public static class IDirectSound3DBuffer_GetMinDistance
{
    public static uint Call(uint self, uint pValue)
    {
        var b = Buffer(self);
        if (b == null || pValue == 0) return DSERR_INVALIDPARAM;
        WriteFloat(pValue, b.MinDistance);
        return DS_OK;
    }
}
