using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Looks up a network by name. Stub: returns NULL.</summary>
[Dll("wsock32.dll"), Ordinal(1101)]
public static class getnetbyname
{
    public static uint Call(uint name) => FailNull(WSANO_DATA);
}
