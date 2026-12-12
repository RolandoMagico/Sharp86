using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the volume outside the cone. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "GetConeOutsideVolume")]
public static class IDirectSound3DBuffer_GetConeOutsideVolume
{
    public static uint Call(uint self, uint pVolume)
    {
        var b = Buffer(self);
        if (b == null || pVolume == 0) return DSERR_INVALIDPARAM;
        M.Write32(pVolume, (uint)b.ConeOutsideVolume);
        return DS_OK;
    }
}
