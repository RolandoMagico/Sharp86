using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Controls the socket mode. Stub: returns SOCKET_ERROR.</summary>
[Dll("ws2_32.dll"), Ordinal(10)]
public static class ioctlsocket
{
    public static int Call(uint s, int cmd, uint argp) => SocketError(WSAENOTSOCK);
}
