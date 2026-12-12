using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Returns the local host name (the Mac's host name). Forwards to ws2_32!gethostname, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(57)]
public static class gethostname
{
    public static int Call(uint name, int nameLen) => Sharp86.Ws2_32.gethostname.Call(name, nameLen);
}
