using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Shuts down a connection. Stub: returns SOCKET_ERROR.</summary>
[Dll("ws2_32.dll"), Ordinal(22)]
public static class shutdown
{
    public static int Call(uint s, int how) => SocketError(WSAENOTSOCK);
}
