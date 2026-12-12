using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the cone angles. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "SetConeAngles")]
public static class IDirectSound3DBuffer_SetConeAngles
{
    public static uint Call(uint self, uint inside, uint outside, uint apply)
    {
        var b = Buffer(self);
        if (b == null || inside > 360 || outside > 360) return DSERR_INVALIDPARAM;
        b.InsideCone = inside; b.OutsideCone = outside;
        return DS_OK;
    }
}
