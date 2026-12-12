using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Closes a socket. Stub: returns SOCKET_ERROR (no sockets exist). Forwards to ws2_32!closesocket, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(3)]
public static class closesocket
{
    public static int Call(uint s) => Sharp86.Ws2_32.closesocket.Call(s);
}
