using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
[Dll("ws2_32.dll")]
public static class WSASendTo
{
    public static int Call(uint s, uint buffers, uint count, uint pSent, uint flags, uint to, int toLen, uint overlapped, uint completion) => SocketError(WSAENOTSOCK);
}
