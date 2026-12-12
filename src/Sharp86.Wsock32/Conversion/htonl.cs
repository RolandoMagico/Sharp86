using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Converts a 32-bit value from host to network byte order. Forwards to ws2_32!htonl, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(8)]
public static class htonl
{
    public static uint Call(uint v) => Sharp86.Ws2_32.htonl.Call(v);
}
