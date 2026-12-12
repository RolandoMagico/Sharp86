using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Reports whether the driver is certified (it is not).</summary>
[Dll(Dll), ComMethod("IDirectSound8", "VerifyCertification")]
public static class IDirectSound8_VerifyCertification
{
    public static uint Call(uint self, uint pCertified)
    {
        if (pCertified == 0) return DSERR_INVALIDPARAM;
        M.Write32(pCertified, 1); // DS_UNCERTIFIED
        return DS_OK;
    }
}
