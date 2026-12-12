using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Looks up a protocol by name. Stub: returns NULL. Forwards to ws2_32!getprotobyname, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(53)]
public static class getprotobyname
{
    public static uint Call(uint name) => Sharp86.Ws2_32.getprotobyname.Call(name);
}
