using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Shuts down a connection. Stub: returns SOCKET_ERROR. Forwards to ws2_32!shutdown, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(22)]
public static class shutdown
{
    public static int Call(uint s, int how) => Sharp86.Ws2_32.shutdown.Call(s, how);
}
