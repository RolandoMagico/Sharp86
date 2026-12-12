using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets the cooperative level (normal, priority, exclusive, write-primary).</summary>
[Dll(Dll), ComMethod("IDirectSound", "SetCooperativeLevel"), ComMethod("IDirectSound8", "SetCooperativeLevel")]
public static class IDirectSound_SetCooperativeLevel
{
    public static uint Call(uint self, uint hwnd, uint level)
    {
        var dev = Device(self);
        if (dev == null || level is < 1 or > 4) return DSERR_INVALIDPARAM;
        dev.CooperativeLevel = level;
        return DS_OK;
    }
}
