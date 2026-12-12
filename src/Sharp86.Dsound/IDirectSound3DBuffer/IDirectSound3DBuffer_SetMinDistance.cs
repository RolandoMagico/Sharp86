using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the minimum distance. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "SetMinDistance")]
public static class IDirectSound3DBuffer_SetMinDistance
{
    public static uint Call(uint self, float value, uint apply)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        b.MinDistance = value;
        return DS_OK;
    }
}
