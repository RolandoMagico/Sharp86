using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Converts an IPv4/IPv6 address string into binary form (1 = ok, 0 = invalid, -1 = bad family).</summary>
[Dll("ws2_32.dll")]
public static class InetPtonW
{
    public static int Call(int family, uint text, uint dst) => PtonCore(family, U(text), dst);
}
