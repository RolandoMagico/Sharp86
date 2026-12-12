using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Looks up a service by port. Stub: returns NULL. Forwards to ws2_32!getservbyport, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(56)]
public static class getservbyport
{
    public static uint Call(int port, uint proto) => Sharp86.Ws2_32.getservbyport.Call(port, proto);
}
