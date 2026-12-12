using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets events that are signaled when playback passes given offsets (or stops).</summary>
[Dll(Dll), ComMethod("IDirectSoundNotify", "SetNotificationPositions")]
public static class IDirectSoundNotify_SetNotificationPositions
{
    public static uint Call(uint self, uint count, uint positions)
    {
        var b = Buffer(self);
        if (b == null || (count > 0 && positions == 0)) return DSERR_INVALIDPARAM;
        if (b.Playing) return DSERR_INVALIDCALL;
        var list = new List<(uint, uint)>();
        for (uint i = 0; i < count; i++)
        {
            uint offset = M.Read32(positions + i * 8), ev = M.Read32(positions + i * 8 + 4);
            if (offset != DSBPN_OFFSETSTOP && offset >= b.Size) return DSERR_INVALIDPARAM;
            list.Add((offset, ev));
        }
        b.Notifications = list;
        return DS_OK;
    }
}
