using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Connects a socket. Stub: returns SOCKET_ERROR. Forwards to ws2_32!connect, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(4)]
public static class connect
{
    public static int Call(uint s, uint name, int nameLen) => Sharp86.Ws2_32.connect.Call(s, name, nameLen);
}
