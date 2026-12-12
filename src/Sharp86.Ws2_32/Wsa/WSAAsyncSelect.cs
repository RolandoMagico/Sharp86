using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Requests window messages for socket events. Stub: returns SOCKET_ERROR.</summary>
[Dll("ws2_32.dll"), Ordinal(101)]
public static class WSAAsyncSelect
{
    public static int Call(uint s, uint hwnd, uint msg, int events) => SocketError(WSAENOTSOCK);
}
