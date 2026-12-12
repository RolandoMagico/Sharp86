using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Converts a 32-bit value from network to host byte order. Forwards to ws2_32!ntohl, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(14)]
public static class ntohl
{
    public static uint Call(uint v) => Sharp86.Ws2_32.ntohl.Call(v);
}
