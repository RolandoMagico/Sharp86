using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Objects from DirectSoundCreate are already initialized.</summary>
[Dll(Dll), ComMethod("IDirectSound", "Initialize"), ComMethod("IDirectSound8", "Initialize")]
public static class IDirectSound_Initialize
{
    public static uint Call(uint self, uint guid) => DSERR_ALREADYINITIALIZED;
}
