using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Looks up a host by name. Stub: returns NULL (WSAHOST_NOT_FOUND). Forwards to ws2_32!gethostbyname, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(52)]
public static class gethostbyname
{
    public static uint Call(uint name) => Sharp86.Ws2_32.gethostbyname.Call(name);
}
