using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the cone orientation. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "GetConeOrientation")]
public static class IDirectSound3DBuffer_GetConeOrientation
{
    public static uint Call(uint self, uint pVector)
    {
        var b = Buffer(self);
        if (b == null || pVector == 0) return DSERR_INVALIDPARAM;
        WriteVector(pVector, b.ConeOrientation);
        return DS_OK;
    }
}
