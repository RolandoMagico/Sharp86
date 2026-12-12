using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the maximum distance. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "SetMaxDistance")]
public static class IDirectSound3DBuffer_SetMaxDistance
{
    public static uint Call(uint self, float value, uint apply)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        b.MaxDistance = value;
        return DS_OK;
    }
}
