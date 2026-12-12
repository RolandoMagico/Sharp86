using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Helper behind the FD_ISSET macro. Forwards to ws2_32!__WSAFDIsSet, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(151)]
public static class __WSAFDIsSet
{
    public static int Call(uint s, uint set) => Sharp86.Ws2_32.__WSAFDIsSet.Call(s, set);
}
