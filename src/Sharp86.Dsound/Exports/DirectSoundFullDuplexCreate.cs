using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Creates a full-duplex device. Stub: there is no recording device.</summary>
[Dll(Dll), Ordinal(10)]
public static class DirectSoundFullDuplexCreate
{
    public static uint Call(uint captureGuid, uint renderGuid, uint captureDesc, uint renderDesc, uint hwnd, uint level, uint ppFullDuplex, uint ppCapture, uint ppRender, uint outer)
    {
        foreach (var p in new[] { ppFullDuplex, ppCapture, ppRender }) if (p != 0) M.Write32(p, 0);
        return DSERR_NODRIVER;
    }
}
