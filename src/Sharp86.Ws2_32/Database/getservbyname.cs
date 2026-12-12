using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Looks up a service by name (built-in table of well-known ports).</summary>
[Dll("ws2_32.dll"), Ordinal(55)]
public static class getservbyname
{
    public static uint Call(uint name, uint proto)
    {
        string n = A(name), p = proto == 0 ? "" : A(proto);
        foreach (var s in Services)
            if (s.name.Equals(n, StringComparison.OrdinalIgnoreCase) && (p.Length == 0 || s.proto.Equals(p, StringComparison.OrdinalIgnoreCase)))
                return ServEnt(s.name, s.port, s.proto);
        return FailNull(WSANO_DATA);
    }
}
