using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Converts an address string ("a.b.c.d:port", "[v6]:port") into a sockaddr.</summary>
[Dll("ws2_32.dll")]
public static class WSAStringToAddressW
{
    public static int Call(uint text, int family, uint protocolInfo, uint addr, uint pLength)
    {
        if (text == 0 || addr == 0 || pLength == 0) return SocketError(WSAEFAULT);
        var parsed = ParseAddressString(U(text), family);
        if (parsed == null) return SocketError(WSAEINVAL);
        uint need = FamilyOf(parsed.Value.ip) == AF_INET6 ? 28u : 16u;
        if (M.Read32(pLength) < need) { M.Write32(pLength, need); return SocketError(WSAEFAULT); }
        M.Write32(pLength, WriteSockaddr(addr, parsed.Value.ip, parsed.Value.port));
        return 0;
    }
}
