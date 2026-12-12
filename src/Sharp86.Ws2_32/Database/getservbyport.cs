using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Looks up a service by port (network byte order; built-in table of well-known ports).</summary>
[Dll("ws2_32.dll"), Ordinal(56)]
public static class getservbyport
{
    public static uint Call(int port, uint proto)
    {
        int hostPort = (ushort)System.Net.IPAddress.NetworkToHostOrder((short)port);
        string p = proto == 0 ? "" : A(proto);
        foreach (var s in Services)
            if (s.port == hostPort && (p.Length == 0 || s.proto.Equals(p, StringComparison.OrdinalIgnoreCase)))
                return ServEnt(s.name, s.port, s.proto);
        return FailNull(WSANO_DATA);
    }
}
