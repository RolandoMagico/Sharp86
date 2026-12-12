using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Looks up a host by address. Stub: returns NULL (WSAHOST_NOT_FOUND). Forwards to ws2_32!gethostbyaddr, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(51)]
public static class gethostbyaddr
{
    public static uint Call(uint addr, int len, int type) => Sharp86.Ws2_32.gethostbyaddr.Call(addr, len, type);
}
