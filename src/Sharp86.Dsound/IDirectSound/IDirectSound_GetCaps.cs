using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the device capabilities (software mixing only).</summary>
[Dll(Dll), ComMethod("IDirectSound", "GetCaps"), ComMethod("IDirectSound8", "GetCaps")]
public static class IDirectSound_GetCaps
{
    public static uint Call(uint self, uint caps)
    {
        if (Device(self) == null || caps == 0 || M.Read32(caps) < 96) return DSERR_INVALIDPARAM;
        M.Fill(caps + 4, 0, 92);
        M.Write32(caps + 4, 0xF1F);         // PRIMARY mono/stereo/8/16 bit, CONTINUOUSRATE, SECONDARY mono/stereo/8/16 bit
        M.Write32(caps + 8, DSBFREQUENCY_MIN);
        M.Write32(caps + 12, DSBFREQUENCY_MAX);
        M.Write32(caps + 16, 1);            // dwPrimaryBuffers
        return DS_OK;
    }
}
