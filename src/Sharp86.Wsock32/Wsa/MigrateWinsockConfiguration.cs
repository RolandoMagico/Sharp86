using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Internal: migrates the WinSock configuration. Stub: returns 0.</summary>
[Dll("wsock32.dll"), Ordinal(24)]
public static class MigrateWinsockConfiguration
{
    public static int Call(uint a, uint b, uint c) => 0;
}
