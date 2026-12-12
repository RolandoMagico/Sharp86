using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Accepts a connection. Stub: no sockets exist, returns INVALID_SOCKET. Forwards to ws2_32!accept, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(1)]
public static class accept
{
    public static uint Call(uint s, uint addr, uint addrLen) => Sharp86.Ws2_32.accept.Call(s, addr, addrLen);
}
