using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Binds a socket to an address. Stub: returns SOCKET_ERROR.</summary>
[Dll("ws2_32.dll"), Ordinal(2)]
public static class bind
{
    public static int Call(uint s, uint name, int nameLen) => SocketError(WSAENOTSOCK);
}
