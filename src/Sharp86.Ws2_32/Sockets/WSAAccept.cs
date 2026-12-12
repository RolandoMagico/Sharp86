using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Accepts a connection with a condition function. Stub: returns INVALID_SOCKET.</summary>
[Dll("ws2_32.dll")]
public static class WSAAccept
{
    public static uint Call(uint s, uint addr, uint addrLen, uint condition, uint data) => FailSocket(WSAENOTSOCK);
}
