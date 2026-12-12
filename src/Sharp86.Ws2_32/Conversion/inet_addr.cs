using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Converts a dotted IPv4 string into an address in network byte order.</summary>
[Dll("ws2_32.dll"), Ordinal(11)]
public static class inet_addr
{
    public static uint Call(uint cp) => ParseIPv4(A(cp)) ?? INADDR_NONE;
}
