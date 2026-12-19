using System.Net;
using System.Net.Sockets;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>
/// ws2_32.dll: hosts, services, protocols and address information. Works without a network for numeric addresses,
/// "localhost" and the own host name: hostent/protoent/servent records and addrinfo lists.
/// </content>
public static partial class Ws2_32
{
    // ------------------------------------------------------------------ protocols and services (no network needed)

    public static readonly (string Name, int Number)[] Protocols = [("ip", 0), ("icmp", 1), ("ggp", 3), ("tcp", 6), ("pup", 12), ("udp", 17), ("idp", 22), ("ipv6", 41), ("icmpv6", 58), ("nd", 77), ("raw", 255)];

    public static readonly (string Name, int Port, string Proto)[] Services =
    [
        ("echo", 7, "tcp"), ("echo", 7, "udp"), ("discard", 9, "tcp"), ("daytime", 13, "tcp"), ("ftp-data", 20, "tcp"),
        ("ftp", 21, "tcp"), ("ssh", 22, "tcp"), ("telnet", 23, "tcp"), ("smtp", 25, "tcp"), ("time", 37, "tcp"),
        ("domain", 53, "tcp"), ("domain", 53, "udp"), ("bootps", 67, "udp"), ("bootpc", 68, "udp"), ("tftp", 69, "udp"),
        ("gopher", 70, "tcp"), ("finger", 79, "tcp"), ("http", 80, "tcp"), ("pop3", 110, "tcp"), ("nntp", 119, "tcp"),
        ("ntp", 123, "udp"), ("imap", 143, "tcp"), ("snmp", 161, "udp"), ("ldap", 389, "tcp"), ("https", 443, "tcp"),
        ("smtps", 465, "tcp"), ("syslog", 514, "udp"), ("imaps", 993, "tcp"), ("pop3s", 995, "tcp"),
    ];

    private static uint hostent;
    private static uint protoent;
    private static uint servent;

    /// <summary>Guest allocations of every addrinfo list, so freeaddrinfo can release them.</summary>
    private static readonly Dictionary<uint, List<uint>> AddrInfoAllocations = new();

    public static string HostName => Environment.MachineName is { Length: > 0 } n ? n : "localhost";

    /// <summary>
    /// Resolves names that need no network: numeric IPv4/IPv6 addresses, "localhost" and the own host name.
    /// Returns null for every other name (no DNS without a network).
    /// </summary>
    public static IPAddress[]? ResolveLocal(string name)
    {
        if (IPAddress.TryParse(name, out var ip) && (ip.AddressFamily == AddressFamily.InterNetworkV6 || name.Count(c => c == '.') == 3))
        {
            return [ip];
        }

        if (name.Equals("localhost", StringComparison.OrdinalIgnoreCase) || name.Equals(HostName, StringComparison.OrdinalIgnoreCase))
        {
            return [IPAddress.Loopback, IPAddress.IPv6Loopback];
        }

        return null;
    }

    /// <summary>Port for a service string: numeric, or a well-known name. Null if unknown.</summary>
    public static int? ServicePort(string? service, int socktype)
    {
        if (string.IsNullOrEmpty(service))
        {
            return 0;
        }

        if (int.TryParse(service, out int p))
        {
            return p is >= 0 and <= 65535 ? p : null;
        }

        string proto = socktype == SOCK_DGRAM ? "udp" : "tcp";
        foreach (var s in Services)
        {
            if (s.Name.Equals(service, StringComparison.OrdinalIgnoreCase) && (socktype == 0 || s.Proto == proto))
            {
                return s.Port;
            }
        }

        return null;
    }

    // ------------------------------------------------------------------ records in static buffers (like Windows, one per thread)

    /// <summary>Fills the static hostent (h_name, h_aliases, h_addrtype, h_length, h_addr_list) with one IPv4 address.</summary>
    public static uint HostEnt(string name, IPAddress ip)
    {
        if (hostent == 0)
        {
            hostent = E.ProcessHeap.Alloc(16 + 4 + 8 + 4 + 256, true);
        }

        uint aliases = hostent + 16, list = aliases + 4, addr = list + 8, nameBuf = addr + 4;
        M.Write32(aliases, 0);
        M.Write(addr, ip.GetAddressBytes());
        M.Write32(list, addr);
        M.Write32(list + 4, 0);
        E.WriteAnsiString(nameBuf, name.Length > 255 ? name[..255] : name);
        M.Write32(hostent, nameBuf);
        M.Write32(hostent + 4, aliases);
        M.Write16(hostent + 8, AF_INET);
        M.Write16(hostent + 10, 4);
        M.Write32(hostent + 12, list);
        return hostent;
    }

    /// <summary>Fills the static protoent (p_name, p_aliases, p_proto).</summary>
    public static uint ProtoEnt(string name, int number)
    {
        if (protoent == 0)
        {
            protoent = E.ProcessHeap.Alloc(12 + 4 + 32, true);
        }

        M.Write32(protoent + 12, 0);
        E.WriteAnsiString(protoent + 16, name);
        M.Write32(protoent, protoent + 16);
        M.Write32(protoent + 4, protoent + 12);
        M.Write16(protoent + 8, (ushort)number);
        return protoent;
    }

    /// <summary>Fills the static servent (s_name, s_aliases, s_port in network order, s_proto).</summary>
    public static uint ServEnt(string name, int port, string proto)
    {
        if (servent == 0)
        {
            servent = E.ProcessHeap.Alloc(16 + 4 + 32 + 8, true);
        }

        M.Write32(servent + 16, 0);
        E.WriteAnsiString(servent + 20, name);
        E.WriteAnsiString(servent + 52, proto);
        M.Write32(servent, servent + 20);
        M.Write32(servent + 4, servent + 16);
        M.Write16(servent + 8, (ushort)IPAddress.HostToNetworkOrder((short)port));
        M.Write32(servent + 12, servent + 52);
        return servent;
    }

    // ------------------------------------------------------------------ addrinfo lists

    /// <summary>
    /// Common part of getaddrinfo and GetAddrInfoW. Returns 0 or a WinSock error code (EAI_*).
    /// ADDRINFO (32 bit): ai_flags, ai_family, ai_socktype, ai_protocol, ai_addrlen, ai_canonname, ai_addr, ai_next.
    /// </summary>
    public static uint GetAddrInfoCore(string? node, string? service, uint hints, uint ppResult, bool wide)
    {
        if (ppResult == 0)
        {
            return WSAEINVAL;
        }

        M.Write32(ppResult, 0);
        uint flags = 0;
        int family = AF_UNSPEC, socktype = 0, protocol = 0;
        if (hints != 0)
        {
            flags = M.Read32(hints);
            family = (int)M.Read32(hints + 4);
            socktype = (int)M.Read32(hints + 8);
            protocol = (int)M.Read32(hints + 12);
        }

        if (family is not (AF_UNSPEC or AF_INET or AF_INET6))
        {
            return Err(WSAEAFNOSUPPORT);
        }

        if (node == null && service == null)
        {
            return Err(WSAHOST_NOT_FOUND);
        }

        int? port = ServicePort(service, socktype);
        if (port == null)
        {
            return Err(WSATYPE_NOT_FOUND);
        }

        IPAddress[]? addrs = node == null
            ? (flags & AI_PASSIVE) != 0 ? [IPAddress.Any, IPAddress.IPv6Any] : [IPAddress.Loopback, IPAddress.IPv6Loopback]
            : (flags & AI_NUMERICHOST) != 0 ? (IPAddress.TryParse(node, out var n) ? [n] : null) : ResolveLocal(node);
        if (addrs == null)
        {
            Trace($"getaddrinfo(\"{node}\") -> WSAHOST_NOT_FOUND (network not available)");
            return Err(WSAHOST_NOT_FOUND);
        }

        addrs = addrs.Where(a => family == AF_UNSPEC || FamilyOf(a) == family).ToArray();
        if (addrs.Length == 0)
        {
            return Err(WSAHOST_NOT_FOUND);
        }

        var types = socktype != 0 ? new[] { (socktype, protocol) } : new[] { (SOCK_STREAM, IPPROTO_TCP), (SOCK_DGRAM, IPPROTO_UDP) };
        var allocs = new List<uint>();
        uint first = 0, prev = 0;
        foreach (var ip in addrs)
        {
            foreach (var (st, proto) in types)
            {
                uint ai = E.ProcessHeap.Alloc(32, true), sa = E.ProcessHeap.Alloc(28, true);
                allocs.Add(ai);
                allocs.Add(sa);
                uint len = WriteSockaddr(sa, ip, port.Value);
                M.Write32(ai, flags);
                M.Write32(ai + 4, (uint)FamilyOf(ip));
                M.Write32(ai + 8, (uint)st);
                M.Write32(ai + 12, (uint)(proto != 0 ? proto : st == SOCK_DGRAM ? IPPROTO_UDP : IPPROTO_TCP));
                M.Write32(ai + 16, len);
                M.Write32(ai + 24, sa);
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
                else
                {
                    M.Write32(prev + 28, ai);
                }

                prev = ai;
            }
        }

        AddrInfoAllocations[first] = allocs;
        M.Write32(ppResult, first);
        E.LastError = 0;
        return 0;
    }

    public static void FreeAddrInfoCore(uint ai)
    {
        if (ai == 0)
        {
            return;
        }

        if (AddrInfoAllocations.Remove(ai, out var allocs))
        {
            foreach (var a in allocs)
            {
                E.ProcessHeap.Free(a);
            }
        }
    }

    /// <summary>Common part of getnameinfo and GetNameInfoW (numeric answers, "localhost" for loopback).</summary>
    public static uint GetNameInfoCore(uint sa, uint saLen, uint host, uint hostLen, uint serv, uint servLen, uint flags, bool wide)
    {
        var addr = ReadSockaddr(sa, saLen);
        if (addr == null)
        {
            return Err(WSAEAFNOSUPPORT);
        }

        var (ip, port) = addr.Value;
        if (host != 0 && hostLen > 0)
        {
            string name = (flags & NI_NUMERICHOST) == 0 && IPAddress.IsLoopback(ip) ? "localhost" : ip.ToString();
            if ((flags & NI_NAMEREQD) != 0 && name == ip.ToString())
            {
                return Err(WSAHOST_NOT_FOUND);
            }

            if (name.Length + 1 > hostLen)
            {
                return Err(WSAEFAULT);
            }

            if (wide)
            {
                M.WriteUtf16(host, name);
            }
            else
            {
                E.WriteAnsiString(host, name);
            }
        }

        if (serv != 0 && servLen > 0)
        {
            string proto = (flags & NI_DGRAM) != 0 ? "udp" : "tcp";
            string s = (flags & NI_NUMERICSERV) == 0 && Services.FirstOrDefault(x => x.Port == port && x.Proto == proto).Name is string n ? n : port.ToString();
            if (s.Length + 1 > servLen)
            {
                return Err(WSAEFAULT);
            }

            if (wide)
            {
                M.WriteUtf16(serv, s);
            }
            else
            {
                E.WriteAnsiString(serv, s);
            }
        }

        E.LastError = 0;
        return 0;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Frees a list returned by getaddrinfo.</summary>
    [Export]
    public static void freeaddrinfo(uint ai) => FreeAddrInfoCore(ai);

    /// <summary>Frees a list returned by GetAddrInfoW.</summary>
    [Export]
    public static void FreeAddrInfoW(uint ai) => FreeAddrInfoCore(ai);

    /// <summary>Resolves host and service names. Works for numeric addresses, "localhost", the own host name and well-known services; other host names fail (WSAHOST_NOT_FOUND) because there is no network.</summary>
    [Export]
    public static uint getaddrinfo(uint node, uint service, uint hints, uint ppResult) => GetAddrInfoCore(node == 0 ? null : A(node), service == 0 ? null : A(service), hints, ppResult, false);

    /// <summary>Resolves host and service names (UTF-16). Works for numeric addresses, "localhost", the own host name and well-known services.</summary>
    [Export]
    public static uint GetAddrInfoW(uint node, uint service, uint hints, uint ppResult) => GetAddrInfoCore(node == 0 ? null : U(node), service == 0 ? null : U(service), hints, ppResult, true);

    /// <summary>Looks up a host by address. Loopback addresses resolve to "localhost"; others return NULL (no network).</summary>
    [Export]
    [Ordinal(51)]
    public static uint gethostbyaddr(uint addr, int len, int type)
    {
        if (addr == 0 || type != AF_INET || len < 4)
        {
            return FailNull(WSAEFAULT);
        }

        var ip = new System.Net.IPAddress(M.ReadBytes(addr, 4));
        if (!System.Net.IPAddress.IsLoopback(ip))
        {
            return FailNull(WSAHOST_NOT_FOUND);
        }

        return HostEnt("localhost", ip);
    }

    /// <summary>Looks up a host by name. Numeric addresses, "localhost" and the own host name are answered locally; other names return NULL (WSAHOST_NOT_FOUND) because there is no network.</summary>
    [Export]
    [Ordinal(52)]
    public static uint gethostbyname(uint name)
    {
        string host = A(name);
        var ip = ResolveLocal(host)?.FirstOrDefault(a => FamilyOf(a) == AF_INET);
        if (ip == null)
        {
            Trace($"gethostbyname(\"{host}\") -> NULL (network not available)");
            return FailNull(WSAHOST_NOT_FOUND);
        }

        return HostEnt(host, ip);
    }

    /// <summary>Returns the local host name (the Mac's host name).</summary>
    [Export]
    [Ordinal(57)]
    public static int gethostname(uint name, int nameLen)
    {
        // The real host name of the Mac is returned
        string host = Environment.MachineName is { Length: > 0 } n ? n : "localhost";
        if (name == 0 || nameLen <= host.Length)
        {
            return SocketError(WSAEFAULT);
        }

        E.WriteAnsiString(name, host);
        return 0;
    }

    /// <summary>Converts a sockaddr into host and service names (numeric, "localhost" for loopback).</summary>
    [Export]
    public static uint getnameinfo(uint sa, uint saLength, uint host, uint hostLength, uint serv, uint servLength, uint flags) => GetNameInfoCore(sa, saLength, host, hostLength, serv, servLength, flags, false);

    /// <summary>Converts a sockaddr into host and service names (UTF-16).</summary>
    [Export]
    public static uint GetNameInfoW(uint sa, uint saLength, uint host, uint hostLength, uint serv, uint servLength, uint flags) => GetNameInfoCore(sa, saLength, host, hostLength, serv, servLength, flags, true);

    /// <summary>Looks up a protocol by name (built-in table: tcp, udp, icmp, …).</summary>
    [Export]
    [Ordinal(53)]
    public static uint getprotobyname(uint name)
    {
        string n = A(name);
        foreach (var (pn, num) in Protocols) if (pn.Equals(n, StringComparison.OrdinalIgnoreCase))
        {
            return ProtoEnt(pn, num);
        }

        return FailNull(WSANO_DATA);
    }

    /// <summary>Looks up a protocol by number (built-in table).</summary>
    [Export]
    [Ordinal(54)]
    public static uint getprotobynumber(int number)
    {
        foreach (var (pn, num) in Protocols) if (num == number)
        {
            return ProtoEnt(pn, num);
        }

        return FailNull(WSANO_DATA);
    }

    /// <summary>Looks up a service by name (built-in table of well-known ports).</summary>
    [Export]
    [Ordinal(55)]
    public static uint getservbyname(uint name, uint proto)
    {
        string n = A(name), p = proto == 0 ? string.Empty : A(proto);
        foreach (var s in Services)
        {
            if (s.Name.Equals(n, StringComparison.OrdinalIgnoreCase) && (p.Length == 0 || s.Proto.Equals(p, StringComparison.OrdinalIgnoreCase)))
            {
                return ServEnt(s.Name, s.Port, s.Proto);
            }
        }

        return FailNull(WSANO_DATA);
    }

    /// <summary>Looks up a service by port (network byte order; built-in table of well-known ports).</summary>
    [Export]
    [Ordinal(56)]
    public static uint getservbyport(int port, uint proto)
    {
        int hostPort = (ushort)System.Net.IPAddress.NetworkToHostOrder((short)port);
        string p = proto == 0 ? string.Empty : A(proto);
        foreach (var s in Services)
        {
            if (s.Port == hostPort && (p.Length == 0 || s.Proto.Equals(p, StringComparison.OrdinalIgnoreCase)))
            {
                return ServEnt(s.Name, s.Port, s.Proto);
            }
        }

        return FailNull(WSANO_DATA);
    }

    // ------------------------------------------------------------------ private helpers

    private static uint Str(string s)
    {
        uint p = E.ProcessHeap.Alloc((uint)s.Length + 1);
        E.WriteAnsiString(p, s);
        return p;
    }

    private static uint Err(uint code)
    {
        E.LastError = code;
        return code;
    }
}
