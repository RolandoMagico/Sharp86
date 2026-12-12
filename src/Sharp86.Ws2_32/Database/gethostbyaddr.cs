using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Looks up a host by address. Loopback addresses resolve to "localhost"; others return NULL (no network).</summary>
[Dll("ws2_32.dll"), Ordinal(51)]
public static class gethostbyaddr
{
    public static uint Call(uint addr, int len, int type)
    {
        if (addr == 0 || type != AF_INET || len < 4) return FailNull(WSAEFAULT);
        var ip = new System.Net.IPAddress(M.ReadBytes(addr, 4));
        if (!System.Net.IPAddress.IsLoopback(ip)) return FailNull(WSAHOST_NOT_FOUND);
        return HostEnt("localhost", ip);
    }
}
