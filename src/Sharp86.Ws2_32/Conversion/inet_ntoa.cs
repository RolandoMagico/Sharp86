using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Converts an IPv4 address (network byte order) into a dotted string.</summary>
[Dll("ws2_32.dll"), Ordinal(12)]
public static class inet_ntoa
{
    public static uint Call(uint inAddr)
    {
        // in_addr is passed by value; the result lives in a static buffer as on Windows
        uint buf = StaticBuffer("inet_ntoa", 16);
        E.WriteAnsiString(buf, $"{inAddr & 0xFF}.{(inAddr >> 8) & 0xFF}.{(inAddr >> 16) & 0xFF}.{inAddr >> 24}");
        return buf;
    }
}
