using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Sets the last WinSock error.</summary>
[Dll("ws2_32.dll"), Ordinal(112)]
public static class WSASetLastError
{
    public static void Call(uint error) => E.LastError = error;
}
