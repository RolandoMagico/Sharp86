using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Creates a socket with a privileged port. Stub: returns INVALID_SOCKET.</summary>
[Dll("wsock32.dll"), Ordinal(1104)]
public static class rresvport
{
    public static uint Call(uint port) => FailSocket(WSAENETDOWN);
}
