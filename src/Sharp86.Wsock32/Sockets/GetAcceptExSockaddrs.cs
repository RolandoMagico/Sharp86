using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Parses the buffer filled by AcceptEx. Stub: returns null addresses.</summary>
[Dll("wsock32.dll"), Ordinal(1142)]
public static class GetAcceptExSockaddrs
{
    public static void Call(uint buf, uint recvLen, uint localLen, uint remoteLen, uint localAddr, uint localAddrLen, uint remoteAddr, uint remoteAddrLen)
    {
        foreach (var p in new[] { localAddr, localAddrLen, remoteAddr, remoteAddrLen }) if (p != 0) M.Write32(p, 0);
    }
}
