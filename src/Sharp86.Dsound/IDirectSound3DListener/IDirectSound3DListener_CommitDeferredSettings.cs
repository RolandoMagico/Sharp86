using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Applies deferred 3D settings. Stored only; positional audio is not applied when mixing.</summary>
[Dll(Dll), ComMethod("IDirectSound3DListener", "CommitDeferredSettings")]
public static class IDirectSound3DListener_CommitDeferredSettings
{
    public static uint Call(uint self) => DS_OK;
}
