using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Removes the blocking hook (WinSock 1.1). Forwards to ws2_32!WSAUnhookBlockingHook, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(110)]
public static class WSAUnhookBlockingHook
{
    public static int Call() => Sharp86.Ws2_32.WSAUnhookBlockingHook.Call();
}
