using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>COM: the DLL stays loaded.</summary>
[Dll(Dll), Ordinal(4)]
public static class DllCanUnloadNow
{
    public static uint Call() => S_FALSE;
}
