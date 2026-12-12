using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Looks up a protocol by name (built-in table: tcp, udp, icmp, …).</summary>
[Dll("ws2_32.dll"), Ordinal(53)]
public static class getprotobyname
{
    public static uint Call(uint name)
    {
        string n = A(name);
        foreach (var (pn, num) in Protocols) if (pn.Equals(n, StringComparison.OrdinalIgnoreCase)) return ProtoEnt(pn, num);
        return FailNull(WSANO_DATA);
    }
}
