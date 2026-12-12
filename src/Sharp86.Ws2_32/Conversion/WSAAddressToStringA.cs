using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Converts a sockaddr into a string ("a.b.c.d:port", "[v6]:port").</summary>
[Dll("ws2_32.dll")]
public static class WSAAddressToStringA
{
    public static int Call(uint addr, uint addrLength, uint protocolInfo, uint output, uint pLength)
    {
        var parsed = ReadSockaddr(addr, addrLength);
        if (parsed == null || pLength == 0) return SocketError(WSAEINVAL);
        string s = AddressToString(parsed.Value.ip, parsed.Value.port);
        if (output == 0 || M.Read32(pLength) < s.Length + 1) { M.Write32(pLength, (uint)s.Length + 1); return SocketError(WSAEFAULT); }
        E.WriteAnsiString(output, s);
        M.Write32(pLength, (uint)s.Length + 1);
        return 0;
    }
}
