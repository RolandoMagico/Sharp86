using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Buffers from CreateSoundBuffer are already initialized.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "Initialize"), ComMethod("IDirectSoundBuffer8", "Initialize")]
public static class IDirectSoundBuffer_Initialize
{
    public static uint Call(uint self, uint ds, uint desc) => DSERR_ALREADYINITIALIZED;
}
