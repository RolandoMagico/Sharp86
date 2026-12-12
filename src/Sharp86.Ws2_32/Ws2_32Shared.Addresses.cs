using System.Net;
using System.Net.Sockets;
using System.Text;
using static Sharp86.Api.W;

namespace Sharp86.Ws2_32;

/// <summary>
/// Address handling that works without a network: numeric addresses, "localhost" and the own host name,
/// sockaddr structures, hostent/protoent/servent records and addrinfo lists.
/// </summary>
public static partial class Ws2_32Shared
{
    public const int AF_UNSPEC = 0, AF_INET = 2, AF_INET6 = 23;
    public const int SOCK_STREAM = 1, SOCK_DGRAM = 2, IPPROTO_TCP = 6, IPPROTO_UDP = 17;
    public const uint AI_PASSIVE = 1, AI_CANONNAME = 2, AI_NUMERICHOST = 4;
    public const uint NI_NUMERICHOST = 2, NI_NAMEREQD = 4, NI_NUMERICSERV = 8, NI_DGRAM = 16;
    public const uint WSAEAFNOSUPPORT = 10047, WSAENOBUFS = 10055, WSATYPE_NOT_FOUND = 10109,
        WSASERVICE_NOT_FOUND = 10108, WSA_E_NO_MORE = 10110, WSA_INVALID_HANDLE = 6, WSA_NOT_ENOUGH_MEMORY = 8;
    public const uint WSA_WAIT_EVENT_0 = 0, WSA_WAIT_TIMEOUT = 258, WSA_WAIT_FAILED = 0xFFFFFFFF, WSA_INFINITE = 0xFFFFFFFF;

    /// <summary>
    /// Resolves names that need no network: numeric IPv4/IPv6 addresses, "localhost" and the own host name.
    /// Returns null for every other name (no DNS without a network).
    /// </summary>
    public static IPAddress[]? ResolveLocal(string name)
    {
        if (IPAddress.TryParse(name, out var ip) && (ip.AddressFamily == AddressFamily.InterNetworkV6 || name.Count(c => c == '.') == 3))
            return [ip];
        if (name.Equals("localhost", StringComparison.OrdinalIgnoreCase) || name.Equals(HostName, StringComparison.OrdinalIgnoreCase))
            return [IPAddress.Loopback, IPAddress.IPv6Loopback];
        return null;
    }

    public static string HostName => Environment.MachineName is { Length: > 0 } n ? n : "localhost";

    public static int FamilyOf(IPAddress ip) => ip.AddressFamily == AddressFamily.InterNetworkV6 ? AF_INET6 : AF_INET;

    /// <summary>Writes a sockaddr_in (16 bytes) or sockaddr_in6 (28 bytes); returns its size.</summary>
    public static uint WriteSockaddr(uint p, IPAddress ip, int port)
    {
        bool v6 = ip.AddressFamily == AddressFamily.InterNetworkV6;
        uint size = v6 ? 28u : 16u;
        M.Fill(p, 0, size);
        M.Write16(p, (ushort)(v6 ? AF_INET6 : AF_INET));
        M.Write16(p + 2, (ushort)IPAddress.HostToNetworkOrder((short)port));
        if (v6) { M.Write(p + 8, ip.GetAddressBytes()); M.Write32(p + 24, (uint)ip.ScopeId); }
        else M.Write(p + 4, ip.GetAddressBytes());
        return size;
    }

    /// <summary>Reads a sockaddr_in/sockaddr_in6; null for other families or a too small length.</summary>
    public static (IPAddress ip, int port)? ReadSockaddr(uint p, uint len)
    {
        if (p == 0 || len < 16) return null;
        ushort family = M.Read16(p);
        int port = (ushort)IPAddress.NetworkToHostOrder((short)M.Read16(p + 2));
        if (family == AF_INET) return (new IPAddress(M.ReadBytes(p + 4, 4)), port);
        if (family == AF_INET6 && len >= 24) return (new IPAddress(M.ReadBytes(p + 8, 16), len >= 28 ? M.Read32(p + 24) : 0), port);
        return null;
    }

    /// <summary>Text form as used by WSAAddressToString: "a.b.c.d:port" or "[v6]:port" (port omitted if 0).</summary>
    public static string AddressToString(IPAddress ip, int port)
    {
        bool v6 = ip.AddressFamily == AddressFamily.InterNetworkV6;
        string a = ip.ToString();
        if (port == 0) return a;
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
            if (close < 0) return null;
            host = s[1..close];
            if (close + 1 < s.Length) { if (s[close + 1] != ':' || !int.TryParse(s[(close + 2)..], out port)) return null; }
        }
        else if (s.Count(c => c == ':') == 1)
        {
            int colon = s.IndexOf(':');
            host = s[..colon];
            if (!int.TryParse(s[(colon + 1)..], out port)) return null;
        }
        if (port is < 0 or > 65535 || !IPAddress.TryParse(host, out var ip)) return null;
        if (family != AF_UNSPEC && FamilyOf(ip) != family) return null;
        if (ip.AddressFamily == AddressFamily.InterNetwork && host.Count(c => c == '.') != 3) return null;
        return (ip, port);
    }

    // ------------------------------------------------------------------ protocols and services (no network needed)

    public static readonly (string name, int number)[] Protocols = [("ip", 0), ("icmp", 1), ("ggp", 3), ("tcp", 6), ("pup", 12), ("udp", 17), ("idp", 22), ("ipv6", 41), ("icmpv6", 58), ("nd", 77), ("raw", 255)];

    public static readonly (string name, int port, string proto)[] Services =
    [
        ("echo", 7, "tcp"), ("echo", 7, "udp"), ("discard", 9, "tcp"), ("daytime", 13, "tcp"), ("ftp-data", 20, "tcp"),
        ("ftp", 21, "tcp"), ("ssh", 22, "tcp"), ("telnet", 23, "tcp"), ("smtp", 25, "tcp"), ("time", 37, "tcp"),
        ("domain", 53, "tcp"), ("domain", 53, "udp"), ("bootps", 67, "udp"), ("bootpc", 68, "udp"), ("tftp", 69, "udp"),
        ("gopher", 70, "tcp"), ("finger", 79, "tcp"), ("http", 80, "tcp"), ("pop3", 110, "tcp"), ("nntp", 119, "tcp"),
        ("ntp", 123, "udp"), ("imap", 143, "tcp"), ("snmp", 161, "udp"), ("ldap", 389, "tcp"), ("https", 443, "tcp"),
        ("smtps", 465, "tcp"), ("syslog", 514, "udp"), ("imaps", 993, "tcp"), ("pop3s", 995, "tcp"),
    ];

    /// <summary>Port for a service string: numeric, or a well-known name. Null if unknown.</summary>
    public static int? ServicePort(string? service, int socktype)
    {
        if (string.IsNullOrEmpty(service)) return 0;
        if (int.TryParse(service, out int p)) return p is >= 0 and <= 65535 ? p : null;
        string proto = socktype == SOCK_DGRAM ? "udp" : "tcp";
        foreach (var s in Services) if (s.name.Equals(service, StringComparison.OrdinalIgnoreCase) && (socktype == 0 || s.proto == proto)) return s.port;
        return null;
    }

    // ------------------------------------------------------------------ records in static buffers (like Windows, one per thread)

    static uint Str(string s) { uint p = E.ProcessHeap.Alloc((uint)s.Length + 1); E.WriteAnsiString(p, s); return p; }

    static uint _hostent, _protoent, _servent;

    /// <summary>Fills the static hostent (h_name, h_aliases, h_addrtype, h_length, h_addr_list) with one IPv4 address.</summary>
    public static uint HostEnt(string name, IPAddress ip)
    {
        if (_hostent == 0) _hostent = E.ProcessHeap.Alloc(16 + 4 + 8 + 4 + 256, true);
        uint aliases = _hostent + 16, list = aliases + 4, addr = list + 8, nameBuf = addr + 4;
        M.Write32(aliases, 0);
        M.Write(addr, ip.GetAddressBytes());
        M.Write32(list, addr); M.Write32(list + 4, 0);
        E.WriteAnsiString(nameBuf, name.Length > 255 ? name[..255] : name);
        M.Write32(_hostent, nameBuf); M.Write32(_hostent + 4, aliases);
        M.Write16(_hostent + 8, AF_INET); M.Write16(_hostent + 10, 4); M.Write32(_hostent + 12, list);
        return _hostent;
    }

    /// <summary>Fills the static protoent (p_name, p_aliases, p_proto).</summary>
    public static uint ProtoEnt(string name, int number)
    {
        if (_protoent == 0) _protoent = E.ProcessHeap.Alloc(12 + 4 + 32, true);
        M.Write32(_protoent + 12, 0);
        E.WriteAnsiString(_protoent + 16, name);
        M.Write32(_protoent, _protoent + 16); M.Write32(_protoent + 4, _protoent + 12); M.Write16(_protoent + 8, (ushort)number);
        return _protoent;
    }

    /// <summary>Fills the static servent (s_name, s_aliases, s_port in network order, s_proto).</summary>
    public static uint ServEnt(string name, int port, string proto)
    {
        if (_servent == 0) _servent = E.ProcessHeap.Alloc(16 + 4 + 32 + 8, true);
        M.Write32(_servent + 16, 0);
        E.WriteAnsiString(_servent + 20, name);
        E.WriteAnsiString(_servent + 52, proto);
        M.Write32(_servent, _servent + 20); M.Write32(_servent + 4, _servent + 16);
        M.Write16(_servent + 8, (ushort)IPAddress.HostToNetworkOrder((short)port)); M.Write32(_servent + 12, _servent + 52);
        return _servent;
    }

    // ------------------------------------------------------------------ addrinfo lists

    /// <summary>Guest allocations of every addrinfo list, so freeaddrinfo can release them.</summary>
    static readonly Dictionary<uint, List<uint>> AddrInfoAllocations = new();

    /// <summary>
    /// Common part of getaddrinfo and GetAddrInfoW. Returns 0 or a WinSock error code (EAI_*).
    /// ADDRINFO (32 bit): ai_flags, ai_family, ai_socktype, ai_protocol, ai_addrlen, ai_canonname, ai_addr, ai_next.
    /// </summary>
    public static uint GetAddrInfoCore(string? node, string? service, uint hints, uint ppResult, bool wide)
    {
        if (ppResult == 0) return WSAEINVAL;
        M.Write32(ppResult, 0);
        uint flags = 0; int family = AF_UNSPEC, socktype = 0, protocol = 0;
        if (hints != 0) { flags = M.Read32(hints); family = (int)M.Read32(hints + 4); socktype = (int)M.Read32(hints + 8); protocol = (int)M.Read32(hints + 12); }
        if (family is not (AF_UNSPEC or AF_INET or AF_INET6)) return Err(WSAEAFNOSUPPORT);
        if (node == null && service == null) return Err(WSAHOST_NOT_FOUND);
        int? port = ServicePort(service, socktype);
        if (port == null) return Err(WSATYPE_NOT_FOUND);

        IPAddress[]? addrs = node == null
            ? (flags & AI_PASSIVE) != 0 ? [IPAddress.Any, IPAddress.IPv6Any] : [IPAddress.Loopback, IPAddress.IPv6Loopback]
            : (flags & AI_NUMERICHOST) != 0 ? (IPAddress.TryParse(node, out var n) ? [n] : null) : ResolveLocal(node);
        if (addrs == null)
        {
            Trace($"getaddrinfo(\"{node}\") -> WSAHOST_NOT_FOUND (network not available)");
            return Err(WSAHOST_NOT_FOUND);
        }
        addrs = addrs.Where(a => family == AF_UNSPEC || FamilyOf(a) == family).ToArray();
        if (addrs.Length == 0) return Err(WSAHOST_NOT_FOUND);

        var types = socktype != 0 ? new[] { (socktype, protocol) } : new[] { (SOCK_STREAM, IPPROTO_TCP), (SOCK_DGRAM, IPPROTO_UDP) };
        var allocs = new List<uint>();
        uint first = 0, prev = 0;
        foreach (var ip in addrs)
            foreach (var (st, proto) in types)
            {
                uint ai = E.ProcessHeap.Alloc(32, true), sa = E.ProcessHeap.Alloc(28, true);
                allocs.Add(ai); allocs.Add(sa);
                uint len = WriteSockaddr(sa, ip, port.Value);
                M.Write32(ai, flags); M.Write32(ai + 4, (uint)FamilyOf(ip)); M.Write32(ai + 8, (uint)st);
                M.Write32(ai + 12, (uint)(proto != 0 ? proto : st == SOCK_DGRAM ? IPPROTO_UDP : IPPROTO_TCP));
                M.Write32(ai + 16, len); M.Write32(ai + 24, sa);
                if (first == 0)
                {
                    first = ai;
                    if ((flags & AI_CANONNAME) != 0)
                    {
                        string canon = node ?? "localhost";
                        uint c = wide ? E.AllocUtf16(canon) : Str(canon);
                        allocs.Add(c);
                        M.Write32(ai + 20, c);
                    }
                }
                else M.Write32(prev + 28, ai);
                prev = ai;
            }
        AddrInfoAllocations[first] = allocs;
        M.Write32(ppResult, first);
        E.LastError = 0;
        return 0;
    }

    static uint Err(uint code) { E.LastError = code; return code; }

    public static void FreeAddrInfoCore(uint ai)
    {
        if (ai == 0) return;
        if (AddrInfoAllocations.Remove(ai, out var allocs)) foreach (var a in allocs) E.ProcessHeap.Free(a);
    }

    /// <summary>Common part of getnameinfo and GetNameInfoW (numeric answers, "localhost" for loopback).</summary>
    public static uint GetNameInfoCore(uint sa, uint saLen, uint host, uint hostLen, uint serv, uint servLen, uint flags, bool wide)
    {
        var addr = ReadSockaddr(sa, saLen);
        if (addr == null) return Err(WSAEAFNOSUPPORT);
        var (ip, port) = addr.Value;
        if (host != 0 && hostLen > 0)
        {
            string name = (flags & NI_NUMERICHOST) == 0 && IPAddress.IsLoopback(ip) ? "localhost" : ip.ToString();
            if ((flags & NI_NAMEREQD) != 0 && name == ip.ToString()) return Err(WSAHOST_NOT_FOUND);
            if (name.Length + 1 > hostLen) return Err(WSAEFAULT);
            if (wide) M.WriteUtf16(host, name); else E.WriteAnsiString(host, name);
        }
        if (serv != 0 && servLen > 0)
        {
            string proto = (flags & NI_DGRAM) != 0 ? "udp" : "tcp";
            string s = (flags & NI_NUMERICSERV) == 0 && Services.FirstOrDefault(x => x.port == port && x.proto == proto).name is string n ? n : port.ToString();
            if (s.Length + 1 > servLen) return Err(WSAEFAULT);
            if (wide) M.WriteUtf16(serv, s); else E.WriteAnsiString(serv, s);
        }
        E.LastError = 0;
        return 0;
    }

    /// <summary>inet_pton: 1 = converted, 0 = invalid text, -1 = unsupported family.</summary>
    public static int PtonCore(int family, string text, uint dst)
    {
        if (family is not (AF_INET or AF_INET6)) { E.LastError = WSAEAFNOSUPPORT; return -1; }
        if (!IPAddress.TryParse(text, out var ip) || FamilyOf(ip) != family) return 0;
        if (family == AF_INET && (text.Count(c => c == '.') != 3 || text.Split('.').Any(p => p.Length == 0 || p.Length > 3 || !p.All(char.IsAsciiDigit)))) return 0;
        M.Write(dst, ip.GetAddressBytes());
        return 1;
    }

    /// <summary>inet_ntop: the text form of an IPv4/IPv6 address, or null.</summary>
    public static string? NtopCore(int family, uint src)
    {
        if (family == AF_INET) return new IPAddress(M.ReadBytes(src, 4)).ToString();
        if (family == AF_INET6) return new IPAddress(M.ReadBytes(src, 16)).ToString();
        E.LastError = WSAEAFNOSUPPORT;
        return null;
    }

    // ------------------------------------------------------------------ WSA events

    public static bool IsSignaled(uint h) => E.Handles.Get(h) is Sharp86.Runtime.EventObject { Signaled: true };
}
