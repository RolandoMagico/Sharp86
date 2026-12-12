using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Converts a dotted IPv4 string into an address in network byte order. Forwards to ws2_32!inet_addr, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(10)]
public static class inet_addr
{
    public static uint Call(uint cp) => Sharp86.Ws2_32.inet_addr.Call(cp);
}
