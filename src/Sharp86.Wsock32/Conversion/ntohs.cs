using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Converts a 16-bit value from network to host byte order. Forwards to ws2_32!ntohs, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(15)]
public static class ntohs
{
    public static uint Call(uint v) => Sharp86.Ws2_32.ntohs.Call(v);
}
