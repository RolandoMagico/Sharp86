using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Enumerates capture devices. Stub: there are none.</summary>
[Dll(Dll), Ordinal(7)]
public static class DirectSoundCaptureEnumerateA
{
    public static uint Call(uint callback, uint context) => DS_OK;
}
