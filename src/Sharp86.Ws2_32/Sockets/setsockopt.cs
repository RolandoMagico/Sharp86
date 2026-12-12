using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Sets a socket option. Stub: returns SOCKET_ERROR.</summary>
[Dll("ws2_32.dll"), Ordinal(21)]
public static class setsockopt
{
    public static int Call(uint s, int level, int optName, uint optVal, int optLen) => SocketError(WSAENOTSOCK);
}
