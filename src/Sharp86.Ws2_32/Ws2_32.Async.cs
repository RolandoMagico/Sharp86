using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ws2_32.dll: asynchronous requests, start-up and blocking hooks.</content>
public static partial class Ws2_32
{
    /// <summary>Number of successful WSAStartup calls not yet balanced by WSACleanup.</summary>
    public static int StartupCount;

    // ------------------------------------------------------------------ exported functions

    /// <summary>Windows exit procedure (16-bit relic). Returns 1.</summary>
    [Export]
    [Ordinal(500)]
    public static int WEP() => 1;

    /// <summary>Asynchronous gethostbyaddr. Stub: returns 0 (failure).</summary>
    [Export]
    [Ordinal(102)]
    public static uint WSAAsyncGetHostByAddr(uint hwnd, uint msg, uint addr, int len, int type, uint buf, int bufLen) => FailNull(WSAENETDOWN);

    /// <summary>Asynchronous gethostbyname. Stub: returns 0 (failure).</summary>
    [Export]
    [Ordinal(103)]
    public static uint WSAAsyncGetHostByName(uint hwnd, uint msg, uint name, uint buf, int bufLen) => FailNull(WSAENETDOWN);

    /// <summary>Asynchronous getprotobyname. Stub: returns 0 (failure).</summary>
    [Export]
    [Ordinal(105)]
    public static uint WSAAsyncGetProtoByName(uint hwnd, uint msg, uint name, uint buf, int bufLen) => FailNull(WSAENETDOWN);

    /// <summary>Asynchronous getprotobynumber. Stub: returns 0 (failure).</summary>
    [Export]
    [Ordinal(104)]
    public static uint WSAAsyncGetProtoByNumber(uint hwnd, uint msg, int number, uint buf, int bufLen) => FailNull(WSAENETDOWN);

    /// <summary>Asynchronous getservbyname. Stub: returns 0 (failure).</summary>
    [Export]
    [Ordinal(107)]
    public static uint WSAAsyncGetServByName(uint hwnd, uint msg, uint name, uint proto, uint buf, int bufLen) => FailNull(WSAENETDOWN);

    /// <summary>Asynchronous getservbyport. Stub: returns 0 (failure).</summary>
    [Export]
    [Ordinal(106)]
    public static uint WSAAsyncGetServByPort(uint hwnd, uint msg, int port, uint proto, uint buf, int bufLen) => FailNull(WSAENETDOWN);

    /// <summary>Requests window messages for socket events. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(101)]
    public static int WSAAsyncSelect(uint s, uint hwnd, uint msg, int events) => SocketError(WSAENOTSOCK);

    /// <summary>Cancels an asynchronous request. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(108)]
    public static int WSACancelAsyncRequest(uint handle) => SocketError(WSAEINVAL);

    /// <summary>Cancels a blocking call (WinSock 1.1).</summary>
    [Export]
    [Ordinal(113)]
    public static int WSACancelBlockingCall() => 0;

    /// <summary>Terminates the use of WinSock.</summary>
    [Export]
    [Ordinal(116)]
    public static int WSACleanup()
    {
        if (StartupCount == 0)
        {
            return SocketError(WSANOTINITIALISED);
        }

        StartupCount--;
        return 0;
    }

    /// <summary>Returns the last WinSock error (the thread's last error value, as on Windows).</summary>
    [Export]
    [Ordinal(111)]
    public static uint WSAGetLastError() => E.LastError;

    /// <summary>Reports whether a blocking call is in progress (WinSock 1.1). Always FALSE.</summary>
    [Export]
    [Ordinal(114)]
    public static bool WSAIsBlocking() => false;

    /// <summary>Installs a blocking hook (WinSock 1.1). Stub: returns NULL.</summary>
    [Export]
    [Ordinal(109)]
    public static uint WSASetBlockingHook(uint fn) => 0;

    /// <summary>Sets the last WinSock error.</summary>
    [Export]
    [Ordinal(112)]
    public static void WSASetLastError(uint error) => E.LastError = error;

    /// <summary>Initializes WinSock. Succeeds (reports version up to 2.2) so that programs can start; the network itself is not available.</summary>
    [Export]
    [Ordinal(115)]
    public static int WSAStartup(uint versionRequested, uint data)
    {
        byte major = (byte)versionRequested, minor = (byte)(versionRequested >> 8);
        if (major < 1 || (major == 1 && minor < 1))
        {
            return (int)WSAVERNOTSUPPORTED;
        }

        ushort version = major > 2 || (major == 2 && minor > 2) ? (ushort)0x0202 : (ushort)versionRequested;
        if (data != 0)
        {
            M.Fill(data, 0, WSADataSize);
            M.Write16(data, version);
            M.Write16(data + 2, 0x0202);
            E.WriteAnsiString(data + 4, "Sharp86 WinSock 2.0 (stub)");
            E.WriteAnsiString(data + 261, "Network not available");
            M.Write16(data + 390, 0xFFFF);
            M.Write16(data + 392, 65467);
        }

        StartupCount++;
        E.LastError = 0;
        return 0;
    }

    /// <summary>Removes the blocking hook (WinSock 1.1).</summary>
    [Export]
    [Ordinal(110)]
    public static int WSAUnhookBlockingHook() => 0;

    /// <summary>Helper behind the FD_ISSET macro.</summary>
    [Export]
    [Ordinal(151)]
    public static int __WSAFDIsSet(uint s, uint set)
    {
        // fd_set: u_int fd_count; SOCKET fd_array[]
        uint count = M.Read32(set);
        for (uint i = 0; i < Math.Min(count, 1024u); i++)
        {
            if (M.Read32(set + 4 + (i * 4)) == s)
            {
                return 1;
            }
        }

        return 0;
    }
}
