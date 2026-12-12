using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
[Dll("ws2_32.dll")]
public static class WSARecvFrom
{
    public static int Call(uint s, uint buffers, uint count, uint pReceived, uint pFlags, uint from, uint fromLen, uint overlapped, uint completion) => SocketError(WSAENOTSOCK);
}
