using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Receives a datagram. Stub: returns SOCKET_ERROR.</summary>
[Dll("ws2_32.dll"), Ordinal(17)]
public static class recvfrom
{
    public static int Call(uint s, uint buf, int len, int flags, uint from, uint fromLen) => SocketError(WSAENOTSOCK);
}
