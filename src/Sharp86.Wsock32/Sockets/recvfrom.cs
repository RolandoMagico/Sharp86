using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Receives a datagram. Stub: returns SOCKET_ERROR. Forwards to ws2_32!recvfrom, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(17)]
public static class recvfrom
{
    public static int Call(uint s, uint buf, int len, int flags, uint from, uint fromLen) => Sharp86.Ws2_32.recvfrom.Call(s, buf, len, flags, from, fromLen);
}
