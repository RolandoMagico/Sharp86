using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Stores the speaker configuration (mixing stays stereo).</summary>
[Dll(Dll), ComMethod("IDirectSound", "SetSpeakerConfig"), ComMethod("IDirectSound8", "SetSpeakerConfig")]
public static class IDirectSound_SetSpeakerConfig
{
    public static uint Call(uint self, uint config)
    {
        var dev = Device(self);
        if (dev == null) return DSERR_INVALIDPARAM;
        dev.SpeakerConfig = config;
        return DS_OK;
    }
}
