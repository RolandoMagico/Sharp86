using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Creates a socket. Stub: the network is reported as down (WSAENETDOWN), returns INVALID_SOCKET. Forwards to ws2_32!socket, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(23)]
public static class socket
{
    public static uint Call(int af, int type, int protocol) => Sharp86.Ws2_32.socket.Call(af, type, protocol);
}
