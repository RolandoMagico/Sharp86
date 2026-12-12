using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Removes the blocking hook (WinSock 1.1).</summary>
[Dll("ws2_32.dll"), Ordinal(110)]
public static class WSAUnhookBlockingHook
{
    public static int Call() => 0;
}
