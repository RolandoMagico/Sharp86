using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Sets a socket option. Stub: returns SOCKET_ERROR. Forwards to ws2_32!setsockopt, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(21)]
public static class setsockopt
{
    public static int Call(uint s, int level, int optName, uint optVal, int optLen) => Sharp86.Ws2_32.setsockopt.Call(s, level, optName, optVal, optLen);
}
