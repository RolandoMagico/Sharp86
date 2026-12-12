using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Converts a 32-bit value from network to host byte order.</summary>
[Dll("ws2_32.dll"), Ordinal(14)]
public static class ntohl
{
    public static uint Call(uint v) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v);
}
