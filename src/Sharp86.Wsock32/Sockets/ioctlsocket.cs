using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Controls the socket mode. Stub: returns SOCKET_ERROR. Forwards to ws2_32!ioctlsocket, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(12)]
public static class ioctlsocket
{
    public static int Call(uint s, int cmd, uint argp) => Sharp86.Ws2_32.ioctlsocket.Call(s, cmd, argp);
}
