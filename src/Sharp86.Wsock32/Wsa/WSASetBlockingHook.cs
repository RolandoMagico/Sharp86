using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Installs a blocking hook (WinSock 1.1). Stub: returns NULL. Forwards to ws2_32!WSASetBlockingHook, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(109)]
public static class WSASetBlockingHook
{
    public static uint Call(uint fn) => Sharp86.Ws2_32.WSASetBlockingHook.Call(fn);
}
