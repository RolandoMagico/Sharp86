using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Moves hardware memory together (nothing to do with software mixing).</summary>
[Dll(Dll), ComMethod("IDirectSound", "Compact"), ComMethod("IDirectSound8", "Compact")]
public static class IDirectSound_Compact
{
    public static uint Call(uint self) => Device(self) == null ? DSERR_INVALIDPARAM : DS_OK;
}
