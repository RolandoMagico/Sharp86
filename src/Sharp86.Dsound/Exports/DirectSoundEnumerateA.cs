using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Enumerates the output devices: "Primary Sound Driver" and the Sharp86 device.</summary>
[Dll(Dll), Ordinal(2)]
public static class DirectSoundEnumerateA
{
    public static uint Call(uint callback, uint context) => Enumerate(callback, context, false);
}
