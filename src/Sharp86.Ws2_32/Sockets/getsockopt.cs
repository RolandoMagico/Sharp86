using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Reads a socket option. Stub: returns SOCKET_ERROR.</summary>
[Dll("ws2_32.dll"), Ordinal(7)]
public static class getsockopt
{
    public static int Call(uint s, int level, int optName, uint optVal, uint optLen) => SocketError(WSAENOTSOCK);
}
