using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Converts a 16-bit value from host to network byte order. Forwards to ws2_32!htons, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(9)]
public static class htons
{
    public static uint Call(uint v) => Sharp86.Ws2_32.htons.Call(v);
}
