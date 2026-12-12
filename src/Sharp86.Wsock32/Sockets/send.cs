using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Sends data. Stub: returns SOCKET_ERROR. Forwards to ws2_32!send, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(19)]
public static class send
{
    public static int Call(uint s, uint buf, int len, int flags) => Sharp86.Ws2_32.send.Call(s, buf, len, flags);
}
