using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Internal: sets the post routine. Stub: returns 0.</summary>
[Dll("wsock32.dll"), Ordinal(1000)]
public static class WSApSetPostRoutine
{
    public static int Call(uint fn) => 0;
}
