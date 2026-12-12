using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Receives data. Stub: returns SOCKET_ERROR. Forwards to ws2_32!recv, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(16)]
public static class recv
{
    public static int Call(uint s, uint buf, int len, int flags) => Sharp86.Ws2_32.recv.Call(s, buf, len, flags);
}
