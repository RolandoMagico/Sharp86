using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Looks up a host by name. Numeric addresses, "localhost" and the own host name are answered locally; other names return NULL (WSAHOST_NOT_FOUND) because there is no network.</summary>
[Dll("ws2_32.dll"), Ordinal(52)]
public static class gethostbyname
{
    public static uint Call(uint name)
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
}
