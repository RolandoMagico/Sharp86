using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Converts a dotted IPv4 string into a network number in host byte order.</summary>
[Dll("wsock32.dll"), Ordinal(1100)]
public static class inet_network
{
    public static uint Call(uint cp) => ParseIPv4(A(cp)) is uint v ? System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v) : INADDR_NONE;
}
