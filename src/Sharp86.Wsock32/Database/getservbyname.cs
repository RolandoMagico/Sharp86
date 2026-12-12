using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Looks up a service by name. Stub: returns NULL. Forwards to ws2_32!getservbyname, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(55)]
public static class getservbyname
{
    public static uint Call(uint name, uint proto) => Sharp86.Ws2_32.getservbyname.Call(name, proto);
}
