using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Terminates the use of WinSock.</summary>
[Dll("ws2_32.dll"), Ordinal(116)]
public static class WSACleanup
{
    public static int Call()
    {
        if (StartupCount == 0) return SocketError(WSANOTINITIALISED);
        StartupCount--;
        return 0;
    }
}
