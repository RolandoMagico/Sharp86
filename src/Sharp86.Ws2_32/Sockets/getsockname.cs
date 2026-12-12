using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Returns the local address. Stub: returns SOCKET_ERROR.</summary>
[Dll("ws2_32.dll"), Ordinal(6)]
public static class getsockname
{
    public static int Call(uint s, uint name, uint nameLen) => SocketError(WSAENOTSOCK);
}
