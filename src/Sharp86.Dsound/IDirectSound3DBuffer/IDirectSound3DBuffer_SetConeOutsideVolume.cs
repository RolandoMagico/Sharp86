using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the volume outside the cone. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "SetConeOutsideVolume")]
public static class IDirectSound3DBuffer_SetConeOutsideVolume
{
    public static uint Call(uint self, int volume, uint apply)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        b.ConeOutsideVolume = volume;
        return DS_OK;
    }
}
