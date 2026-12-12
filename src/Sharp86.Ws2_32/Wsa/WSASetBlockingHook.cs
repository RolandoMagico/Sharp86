using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Installs a blocking hook (WinSock 1.1). Stub: returns NULL.</summary>
[Dll("ws2_32.dll"), Ordinal(109)]
public static class WSASetBlockingHook
{
    public static uint Call(uint fn) => 0;
}
