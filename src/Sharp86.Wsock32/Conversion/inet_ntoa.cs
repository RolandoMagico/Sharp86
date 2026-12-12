using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Converts an IPv4 address (network byte order) into a dotted string. Forwards to ws2_32!inet_ntoa, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(11)]
public static class inet_ntoa
{
    public static uint Call(uint inAddr) => Sharp86.Ws2_32.inet_ntoa.Call(inAddr);
}
