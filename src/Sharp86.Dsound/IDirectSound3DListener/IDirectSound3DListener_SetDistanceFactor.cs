using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the distance factor. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DListener", "SetDistanceFactor")]
public static class IDirectSound3DListener_SetDistanceFactor
{
    public static uint Call(uint self, float value, uint apply)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        b.DistanceFactor = value;
        return DS_OK;
    }
}
