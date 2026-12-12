using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Returns the last WinSock error (the thread's last error value, as on Windows).</summary>
[Dll("ws2_32.dll"), Ordinal(111)]
public static class WSAGetLastError
{
    public static uint Call() => E.LastError;
}
