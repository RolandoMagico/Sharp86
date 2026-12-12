using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Sends a datagram. Stub: returns SOCKET_ERROR. Forwards to ws2_32!sendto, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(20)]
public static class sendto
{
    public static int Call(uint s, uint buf, int len, int flags, uint to, int toLen) => Sharp86.Ws2_32.sendto.Call(s, buf, len, flags, to, toLen);
}
