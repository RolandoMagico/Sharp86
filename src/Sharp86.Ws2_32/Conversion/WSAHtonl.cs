using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Byte-order conversion tied to a socket. Stub: no socket can exist, returns SOCKET_ERROR (use htonl/htons instead).</summary>
[Dll("ws2_32.dll")]
public static class WSAHtonl
{
    public static int Call(uint s, uint value, uint pResult) => SocketError(WSAENOTSOCK);
}
