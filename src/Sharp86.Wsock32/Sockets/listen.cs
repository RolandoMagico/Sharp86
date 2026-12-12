using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Puts a socket into listening state. Stub: returns SOCKET_ERROR. Forwards to ws2_32!listen, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(13)]
public static class listen
{
    public static int Call(uint s, int backlog) => Sharp86.Ws2_32.listen.Call(s, backlog);
}
