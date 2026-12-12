using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Executes a remote command (BSD rexec). Stub: returns INVALID_SOCKET.</summary>
[Dll("wsock32.dll"), Ordinal(1103)]
public static class rexec
{
    public static uint Call(uint ahost, int port, uint user, uint passwd, uint cmd, uint fd2p) => FailSocket(WSAENETDOWN);
}
