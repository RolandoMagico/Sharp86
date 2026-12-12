using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Allocates resources for a deferred buffer (always software).</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer8", "AcquireResources")]
public static class IDirectSoundBuffer8_AcquireResources
{
    public static uint Call(uint self, uint flags, uint count, uint results) => DS_OK;
}
