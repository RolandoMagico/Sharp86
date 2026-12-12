using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the cone orientation. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "SetConeOrientation")]
public static class IDirectSound3DBuffer_SetConeOrientation
{
    public static uint Call(uint self, float x, float y, float z, uint apply)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        b.ConeOrientation = [x, y, z];
        return DS_OK;
    }
}
