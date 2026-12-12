using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Microsoft extension of recv. Stub: returns SOCKET_ERROR.</summary>
[Dll("wsock32.dll"), Ordinal(1107)]
public static class WSARecvEx
{
    public static int Call(uint s, uint buf, int len, uint flags) => SocketError(WSAENOTSOCK);
}
