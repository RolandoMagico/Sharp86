using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Reads a socket option. Stub: returns SOCKET_ERROR. Forwards to ws2_32!getsockopt, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(7)]
public static class getsockopt
{
    public static int Call(uint s, int level, int optName, uint optVal, uint optLen) => Sharp86.Ws2_32.getsockopt.Call(s, level, optName, optVal, optLen);
}
