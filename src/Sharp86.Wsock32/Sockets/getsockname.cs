using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Returns the local address. Stub: returns SOCKET_ERROR. Forwards to ws2_32!getsockname, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(6)]
public static class getsockname
{
    public static int Call(uint s, uint name, uint nameLen) => Sharp86.Ws2_32.getsockname.Call(s, name, nameLen);
}
