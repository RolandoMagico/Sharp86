using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the cone angles. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DBuffer", "GetConeAngles")]
public static class IDirectSound3DBuffer_GetConeAngles
{
    public static uint Call(uint self, uint pInside, uint pOutside)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        if (pInside != 0) M.Write32(pInside, b.InsideCone);
        if (pOutside != 0) M.Write32(pOutside, b.OutsideCone);
        return DS_OK;
    }
}
