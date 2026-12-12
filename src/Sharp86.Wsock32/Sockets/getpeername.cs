using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Returns the peer address. Stub: returns SOCKET_ERROR. Forwards to ws2_32!getpeername, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(5)]
public static class getpeername
{
    public static int Call(uint s, uint name, uint nameLen) => Sharp86.Ws2_32.getpeername.Call(s, name, nameLen);
}
