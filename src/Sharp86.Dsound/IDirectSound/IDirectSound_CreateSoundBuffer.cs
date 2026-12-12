using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Creates the primary buffer or a secondary sound buffer.</summary>
[Dll(Dll), ComMethod("IDirectSound", "CreateSoundBuffer"), ComMethod("IDirectSound8", "CreateSoundBuffer")]
public static class IDirectSound_CreateSoundBuffer
{
    public static uint Call(uint self, uint desc, uint ppBuffer, uint outer)
    {
        var dev = Device(self);
        if (dev == null || desc == 0 || ppBuffer == 0) return DSERR_INVALIDPARAM;
        if (outer != 0) return DSERR_NOAGGREGATION;
        M.Write32(ppBuffer, 0);
        return CreateBuffer(dev, desc, ppBuffer);
    }
}
