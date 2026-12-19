using System.Net.Sockets;
using System.Net;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>ws2_32.dll: address conversion.</summary>
public static partial class Ws2_32
{
    public static int FamilyOf(IPAddress ip) => ip.AddressFamily == AddressFamily.InterNetworkV6 ? AF_INET6 : AF_INET;

    /// <summary>Writes a sockaddr_in (16 bytes) or sockaddr_in6 (28 bytes); returns its size.</summary>
    public static uint WriteSockaddr(uint p, IPAddress ip, int port)
    {
        bool v6 = ip.AddressFamily == AddressFamily.InterNetworkV6;
        uint size = v6 ? 28u : 16u;
        M.Fill(p, 0, size);
        M.Write16(p, (ushort)(v6 ? AF_INET6 : AF_INET));
        M.Write16(p + 2, (ushort)IPAddress.HostToNetworkOrder((short)port));
        if (v6)
        {
            M.Write(p + 8, ip.GetAddressBytes());
            M.Write32(p + 24, (uint)ip.ScopeId);
        }
        else
        {
            M.Write(p + 4, ip.GetAddressBytes());
        }

        return size;
    }

    /// <summary>Reads a sockaddr_in/sockaddr_in6; null for other families or a too small length.</summary>
    public static (IPAddress ip, int port)? ReadSockaddr(uint p, uint len)
    {
        if (p == 0 || len < 16)
        {
            return null;
        }

        ushort family = M.Read16(p);
        int port = (ushort)IPAddress.NetworkToHostOrder((short)M.Read16(p + 2));
        if (family == AF_INET)
        {
            return (new IPAddress(M.ReadBytes(p + 4, 4)), port);
        }

        if (family == AF_INET6 && len >= 24)
        {
            return (new IPAddress(M.ReadBytes(p + 8, 16), len >= 28 ? M.Read32(p + 24) : 0), port);
        }

        return null;
    }

    /// <summary>Text form as used by WSAAddressToString: "a.b.c.d:port" or "[v6]:port" (port omitted if 0).</summary>
    public static string AddressToString(IPAddress ip, int port)
    {
        bool v6 = ip.AddressFamily == AddressFamily.InterNetworkV6;
        string a = ip.ToString();
        if (port == 0)
        {
            return a;
        }

        return v6 ? $"[{a}]:{port}" : $"{a}:{port}";
    }

    /// <summary>Parses "a.b.c.d", "a.b.c.d:port", "v6", "[v6]" or "[v6]:port".</summary>
    public static (IPAddress ip, int port)? ParseAddressString(string s, int family)
    {
        s = s.Trim();
        int port = 0;
        string host = s;
        if (s.StartsWith('['))
        {
            int close = s.IndexOf(']');
            if (close < 0)
            {
                return null;
            }

            host = s[1..close];
            if (close + 1 < s.Length)
            {
                if (s[close + 1] != ':' || !int.TryParse(s[(close + 2)..], out port))
                {
                    return null;
                }
            }
        }
        else if (s.Count(c => c == ':') == 1)
        {
            int colon = s.IndexOf(':');
            host = s[..colon];
            if (!int.TryParse(s[(colon + 1)..], out port))
            {
                return null;
            }
        }

        if (port is < 0 or > 65535 || !IPAddress.TryParse(host, out var ip))
        {
            return null;
        }

        if (family != AF_UNSPEC && FamilyOf(ip) != family)
        {
            return null;
        }

        if (ip.AddressFamily == AddressFamily.InterNetwork && host.Count(c => c == '.') != 3)
        {
            return null;
        }

        return (ip, port);
    }

    /// <summary>inet_pton: 1 = converted, 0 = invalid text, -1 = unsupported family.</summary>
    public static int PtonCore(int family, string text, uint dst)
    {
        if (family is not (AF_INET or AF_INET6))
        {
            E.LastError = WSAEAFNOSUPPORT;
            return -1;
        }

        if (!IPAddress.TryParse(text, out var ip) || FamilyOf(ip) != family)
        {
            return 0;
        }

        if (family == AF_INET && (text.Count(c => c == '.') != 3 || text.Split('.').Any(p => p.Length == 0 || p.Length > 3 || !p.All(char.IsAsciiDigit))))
        {
            return 0;
        }

        M.Write(dst, ip.GetAddressBytes());
        return 1;
    }

    /// <summary>inet_ntop: the text form of an IPv4/IPv6 address, or null.</summary>
    public static string? NtopCore(int family, uint src)
    {
        if (family == AF_INET)
        {
            return new IPAddress(M.ReadBytes(src, 4)).ToString();
        }

        if (family == AF_INET6)
        {
            return new IPAddress(M.ReadBytes(src, 16)).ToString();
        }

        E.LastError = WSAEAFNOSUPPORT;
        return null;
    }

    /// <summary>Parses "a.b.c.d" (also the short forms a, a.b, a.b.c and hex/octal parts) into network byte order.</summary>
    public static uint? ParseIPv4(string s)
    {
        s = s.Trim();
        if (s.Length == 0)
        {
            return null;
        }

        var parts = s.Split('.');
        if (parts.Length > 4)
        {
            return null;
        }

        var values = new ulong[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            if (p.Length == 0)
            {
                return null;
            }

            try
            {
                values[i] = p.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                    ? Convert.ToUInt64(p[2..], 16)
                    : p.Length > 1 && p[0] == '0' ? Convert.ToUInt64(p, 8) : ulong.Parse(p);
            }
            catch
            {
                return null;
            }
        }

        ulong host = parts.Length switch
        {
            1 => values[0],
            2 => (values[0] << 24) | values[1],
            3 => (values[0] << 24) | (values[1] << 16) | values[2],
            _ => (values[0] << 24) | (values[1] << 16) | (values[2] << 8) | values[3],
        };
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (values[i] > 255)
            {
                return null;
            }
        }

        if (host > uint.MaxValue)
        {
            return null;
        }

        return System.Buffers.Binary.BinaryPrimitives.ReverseEndianness((uint)host);
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Converts a 32-bit value from host to network byte order.</summary>
    [Export]
    [Ordinal(8)]
    public static uint htonl(uint v) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v);

    /// <summary>Converts a 16-bit value from host to network byte order.</summary>
    [Export]
    [Ordinal(9)]
    public static uint htons(uint v) => (uint)System.Buffers.Binary.BinaryPrimitives.ReverseEndianness((ushort)v);

    /// <summary>Converts a binary IPv4/IPv6 address into its text form.</summary>
    [Export]
    public static uint InetNtopW(int family, uint src, uint buffer, uint size)
    {
        string? s = NtopCore(family, src);
        if (s == null)
        {
            return 0;
        }

        if (buffer == 0 || size < s.Length + 1)
        {
            return FailNull(WSAEINVAL);
        }

        M.WriteUtf16(buffer, s);
        return buffer;
    }

    /// <summary>Converts an IPv4/IPv6 address string into binary form (1 = ok, 0 = invalid, -1 = bad family).</summary>
    [Export]
    public static int InetPtonW(int family, uint text, uint dst) => PtonCore(family, U(text), dst);

    /// <summary>Converts a dotted IPv4 string into an address in network byte order.</summary>
    [Export]
    [Ordinal(11)]
    public static uint inet_addr(uint cp) => ParseIPv4(A(cp)) ?? INADDR_NONE;

    /// <summary>Converts an IPv4 address (network byte order) into a dotted string.</summary>
    [Export]
    [Ordinal(12)]
    public static uint inet_ntoa(uint inAddr)
    {
        // in_addr is passed by value; the result lives in a static buffer as on Windows
        uint buf = StaticBuffer("inet_ntoa", 16);
        E.WriteAnsiString(buf, $"{inAddr & 0xFF}.{(inAddr >> 8) & 0xFF}.{(inAddr >> 16) & 0xFF}.{inAddr >> 24}");
        return buf;
    }

    /// <summary>Converts a binary IPv4/IPv6 address into its text form.</summary>
    [Export]
    public static uint inet_ntop(int family, uint src, uint buffer, uint size)
    {
        string? s = NtopCore(family, src);
        if (s == null)
        {
            return 0;
        }

        if (buffer == 0 || size < s.Length + 1)
        {
            return FailNull(WSAEINVAL);
        }

        E.WriteAnsiString(buffer, s);
        return buffer;
    }

    /// <summary>Converts an IPv4/IPv6 address string into binary form (1 = ok, 0 = invalid, -1 = bad family).</summary>
    [Export]
    public static int inet_pton(int family, uint text, uint dst) => PtonCore(family, A(text), dst);

    /// <summary>Converts a 32-bit value from network to host byte order.</summary>
    [Export]
    [Ordinal(14)]
    public static uint ntohl(uint v) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v);

    /// <summary>Converts a 16-bit value from network to host byte order.</summary>
    [Export]
    [Ordinal(15)]
    public static uint ntohs(uint v) => (uint)System.Buffers.Binary.BinaryPrimitives.ReverseEndianness((ushort)v);

    /// <summary>Converts a sockaddr into a string ("a.b.c.d:port", "[v6]:port").</summary>
    [Export]
    public static int WSAAddressToStringA(uint addr, uint addrLength, uint protocolInfo, uint output, uint pLength)
    {
        var parsed = ReadSockaddr(addr, addrLength);
        if (parsed == null || pLength == 0)
        {
            return SocketError(WSAEINVAL);
        }

        string s = AddressToString(parsed.Value.ip, parsed.Value.port);
        if (output == 0 || M.Read32(pLength) < s.Length + 1)
        {
            M.Write32(pLength, (uint)s.Length + 1);
            return SocketError(WSAEFAULT);
        }

        E.WriteAnsiString(output, s);
        M.Write32(pLength, (uint)s.Length + 1);
        return 0;
    }

    /// <summary>Converts a sockaddr into a string ("a.b.c.d:port", "[v6]:port").</summary>
    [Export]
    public static int WSAAddressToStringW(uint addr, uint addrLength, uint protocolInfo, uint output, uint pLength)
    {
        var parsed = ReadSockaddr(addr, addrLength);
        if (parsed == null || pLength == 0)
        {
            return SocketError(WSAEINVAL);
        }

        string s = AddressToString(parsed.Value.ip, parsed.Value.port);
        if (output == 0 || M.Read32(pLength) < s.Length + 1)
        {
            M.Write32(pLength, (uint)s.Length + 1);
            return SocketError(WSAEFAULT);
        }

        M.WriteUtf16(output, s);
        M.Write32(pLength, (uint)s.Length + 1);
        return 0;
    }

    /// <summary>Byte-order conversion tied to a socket. Stub: no socket can exist, returns SOCKET_ERROR (use htonl/htons instead).</summary>
    [Export]
    public static int WSAHtonl(uint s, uint value, uint pResult) => SocketError(WSAENOTSOCK);

    /// <summary>Byte-order conversion tied to a socket. Stub: no socket can exist, returns SOCKET_ERROR (use htonl/htons instead).</summary>
    [Export]
    public static int WSAHtons(uint s, uint value, uint pResult) => SocketError(WSAENOTSOCK);

    /// <summary>Byte-order conversion tied to a socket. Stub: no socket can exist, returns SOCKET_ERROR (use htonl/htons instead).</summary>
    [Export]
    public static int WSANtohl(uint s, uint value, uint pResult) => SocketError(WSAENOTSOCK);

    /// <summary>Byte-order conversion tied to a socket. Stub: no socket can exist, returns SOCKET_ERROR (use htonl/htons instead).</summary>
    [Export]
    public static int WSANtohs(uint s, uint value, uint pResult) => SocketError(WSAENOTSOCK);

    /// <summary>Converts an address string ("a.b.c.d:port", "[v6]:port") into a sockaddr.</summary>
    [Export]
    public static int WSAStringToAddressA(uint text, int family, uint protocolInfo, uint addr, uint pLength)
    {
        if (text == 0 || addr == 0 || pLength == 0)
        {
            return SocketError(WSAEFAULT);
        }

        var parsed = ParseAddressString(A(text), family);
        if (parsed == null)
        {
            return SocketError(WSAEINVAL);
        }

        uint need = FamilyOf(parsed.Value.ip) == AF_INET6 ? 28u : 16u;
        if (M.Read32(pLength) < need)
        {
            M.Write32(pLength, need);
            return SocketError(WSAEFAULT);
        }

        M.Write32(pLength, WriteSockaddr(addr, parsed.Value.ip, parsed.Value.port));
        return 0;
    }

    /// <summary>Converts an address string ("a.b.c.d:port", "[v6]:port") into a sockaddr.</summary>
    [Export]
    public static int WSAStringToAddressW(uint text, int family, uint protocolInfo, uint addr, uint pLength)
    {
        if (text == 0 || addr == 0 || pLength == 0)
        {
            return SocketError(WSAEFAULT);
        }

        var parsed = ParseAddressString(U(text), family);
        if (parsed == null)
        {
            return SocketError(WSAEINVAL);
        }

        uint need = FamilyOf(parsed.Value.ip) == AF_INET6 ? 28u : 16u;
        if (M.Read32(pLength) < need)
        {
            M.Write32(pLength, need);
            return SocketError(WSAEFAULT);
        }

        M.Write32(pLength, WriteSockaddr(addr, parsed.Value.ip, parsed.Value.port));
        return 0;
    }
}
