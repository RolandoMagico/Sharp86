using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
[Dll("ws2_32.dll")]
public static class WSAIoctl
{
    public static int Call(uint s, uint code, uint inBuf, uint inLen, uint outBuf, uint outLen, uint pReturned, uint overlapped, uint completion) => SocketError(WSAENOTSOCK);
}
