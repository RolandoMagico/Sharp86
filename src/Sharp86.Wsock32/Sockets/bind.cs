using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Binds a socket to an address. Stub: returns SOCKET_ERROR. Forwards to ws2_32!bind, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(2)]
public static class bind
{
    public static int Call(uint s, uint name, int nameLen) => Sharp86.Ws2_32.bind.Call(s, name, nameLen);
}
