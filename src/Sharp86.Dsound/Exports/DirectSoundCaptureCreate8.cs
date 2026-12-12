using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Creates a capture device. Stub: there is no recording device.</summary>
[Dll(Dll), Ordinal(12)]
public static class DirectSoundCaptureCreate8
{
    public static uint Call(uint guid, uint ppDsc, uint outer)
    {
        if (ppDsc != 0) M.Write32(ppDsc, 0);
        return DSERR_NODRIVER;
    }
}
