using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Returns the local host name (the Mac's host name).</summary>
[Dll("ws2_32.dll"), Ordinal(57)]
public static class gethostname
{
    public static int Call(uint name, int nameLen)
    {
        // The real host name of the Mac is returned
        string host = Environment.MachineName is { Length: > 0 } n ? n : "localhost";
        if (name == 0 || nameLen <= host.Length) return SocketError(WSAEFAULT);
        E.WriteAnsiString(name, host);
        return 0;
    }
}
