using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Converts a 16-bit value from network to host byte order.</summary>
[Dll("ws2_32.dll"), Ordinal(15)]
public static class ntohs
{
    public static uint Call(uint v) => (uint)System.Buffers.Binary.BinaryPrimitives.ReverseEndianness((ushort)v);
}
