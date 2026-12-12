using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Accepts a connection. Stub: no sockets exist, returns INVALID_SOCKET.</summary>
[Dll("ws2_32.dll"), Ordinal(1)]
public static class accept
{
    public static uint Call(uint s, uint addr, uint addrLen) => FailSocket(WSAENOTSOCK);
}
