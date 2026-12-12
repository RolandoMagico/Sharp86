using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Stops playback; the position is kept.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "Stop"), ComMethod("IDirectSoundBuffer8", "Stop")]
public static class IDirectSoundBuffer_Stop
{
    public static uint Call(uint self)
    {
        var b = Buffer(self);
        if (b == null) return DSERR_INVALIDPARAM;
        b.Stop();
        return DS_OK;
    }
}
