using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>
/// ws2_32.dll (WinSock 2: name resolution, addresses, events): constants, errors and static buffers (wsock32.dll uses them too).
/// The stubs let programs that use WinSock start up (WSAStartup succeeds, host name and
/// address conversions work), but every real network operation fails with a WinSock error.
/// </summary>
[Dll("ws2_32.dll")]
public static partial class Ws2_32
{
    public const int AF_UNSPEC = 0;
    public const int AF_INET = 2;
    public const int AF_INET6 = 23;
    public const int SOCK_STREAM = 1;
    public const int SOCK_DGRAM = 2;
    public const int IPPROTO_TCP = 6;
    public const int IPPROTO_UDP = 17;
    public const uint AI_PASSIVE = 1;
    public const uint AI_CANONNAME = 2;
    public const uint AI_NUMERICHOST = 4;
    public const uint NI_NUMERICHOST = 2;
    public const uint NI_NAMEREQD = 4;
    public const uint NI_NUMERICSERV = 8;
    public const uint NI_DGRAM = 16;
    public const uint WSAEAFNOSUPPORT = 10047;
    public const uint WSAENOBUFS = 10055;
    public const uint WSATYPE_NOT_FOUND = 10109;
    public const uint WSASERVICE_NOT_FOUND = 10108;
    public const uint WSA_E_NO_MORE = 10110;
    public const uint WSA_INVALID_HANDLE = 6;
    public const uint WSA_NOT_ENOUGH_MEMORY = 8;
    public const uint WSA_WAIT_EVENT_0 = 0;
    public const uint WSA_WAIT_TIMEOUT = 258;
    public const uint WSA_WAIT_FAILED = 0xFFFFFFFF;
    public const uint WSA_INFINITE = 0xFFFFFFFF;

    public const uint INVALID_SOCKET = 0xFFFFFFFF;
    public const int SOCKET_ERROR = -1;
    public const uint INADDR_NONE = 0xFFFFFFFF;
    public const uint WSADataSize = 400;

    public const uint WSAEACCES = 10013;
    public const uint WSAEFAULT = 10014;
    public const uint WSAEINVAL = 10022;
    public const uint WSAENOTSOCK = 10038;
    public const uint WSAENETDOWN = 10050;
    public const uint WSAVERNOTSUPPORTED = 10092;
    public const uint WSANOTINITIALISED = 10093;
    public const uint WSAHOST_NOT_FOUND = 11001;
    public const uint WSANO_DATA = 11004;

    /// <summary>Sets the WinSock error and returns SOCKET_ERROR.</summary>
    public static int SocketError(uint error)
    {
        E.LastError = error;
        return SOCKET_ERROR;
    }

    /// <summary>Sets the WinSock error and returns INVALID_SOCKET.</summary>
    public static uint FailSocket(uint error)
    {
        E.LastError = error;
        return INVALID_SOCKET;
    }

    /// <summary>Sets the WinSock error and returns NULL.</summary>
    public static uint FailNull(uint error)
    {
        E.LastError = error;
        return 0;
    }

    /// <summary>Writes a line to the API trace (only with --trace).</summary>
    public static void Trace(string message)
    {
        if (E.Options.Trace)
        {
            E.Log("[winsock] " + message);
        }
    }

    /// <summary>Per-function static buffer in guest memory (like the CRT's static result buffers).</summary>
    public static uint StaticBuffer(string key, uint size)
    {
        if (!E.State.TryGetValue("winsock:" + key, out var p))
        {
            E.State["winsock:" + key] = p = E.ProcessHeap.Alloc(size, true);
        }

        return (uint)p;
    }
}
