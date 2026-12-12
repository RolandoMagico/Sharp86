using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns the speaker configuration (stereo).</summary>
[Dll(Dll), ComMethod("IDirectSound", "GetSpeakerConfig"), ComMethod("IDirectSound8", "GetSpeakerConfig")]
public static class IDirectSound_GetSpeakerConfig
{
    public static uint Call(uint self, uint pConfig)
    {
        var dev = Device(self);
        if (dev == null || pConfig == 0) return DSERR_INVALIDPARAM;
        M.Write32(pConfig, dev.SpeakerConfig);
        return DS_OK;
    }
}
