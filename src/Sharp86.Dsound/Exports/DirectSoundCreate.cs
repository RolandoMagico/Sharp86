using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Creates the DirectSound device object (IDirectSound).</summary>
[Dll(Dll), Ordinal(1)]
public static class DirectSoundCreate
{
    public static uint Call(uint guid, uint ppDs, uint outer) => CreateDevice(guid, ppDs, outer, false);
}
