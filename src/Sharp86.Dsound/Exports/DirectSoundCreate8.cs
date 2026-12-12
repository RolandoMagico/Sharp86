using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Creates the DirectSound 8 device object (IDirectSound8).</summary>
[Dll(Dll), Ordinal(11)]
public static class DirectSoundCreate8
{
    public static uint Call(uint guid, uint ppDs, uint outer) => CreateDevice(guid, ppDs, outer, true);
}
