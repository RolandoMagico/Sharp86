using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Sets the last WinSock error. Forwards to ws2_32!WSASetLastError, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(112)]
public static class WSASetLastError
{
    public static void Call(uint error) => Sharp86.Ws2_32.WSASetLastError.Call(error);
}
