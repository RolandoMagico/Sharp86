using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the distance factor. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DListener", "GetDistanceFactor")]
public static class IDirectSound3DListener_GetDistanceFactor
{
    public static uint Call(uint self, uint pValue)
    {
        var b = Buffer(self);
        if (b == null || pValue == 0) return DSERR_INVALIDPARAM;
        WriteFloat(pValue, b.DistanceFactor);
        return DS_OK;
    }
}
