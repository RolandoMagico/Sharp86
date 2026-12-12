using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Maps a default device GUID to the actual device GUID.</summary>
[Dll(Dll), Ordinal(9)]
public static class GetDeviceID
{
    public static uint Call(uint src, uint dest)
    {
        if (dest == 0) return DSERR_INVALIDPARAM;
        Sharp86.Runtime.ComRegistry.WriteGuid(dest, DeviceGuid);
        return DS_OK;
    }
}
