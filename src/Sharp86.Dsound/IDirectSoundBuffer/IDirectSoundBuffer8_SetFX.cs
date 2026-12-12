using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Sets DMO effects (echo, reverb …). Not supported.</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer8", "SetFX")]
public static class IDirectSoundBuffer8_SetFX
{
    public static uint Call(uint self, uint count, uint descs, uint results) => count == 0 ? DS_OK : DSERR_UNSUPPORTED;
}
