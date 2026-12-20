using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <content>wsock32.dll: asynchronous requests, start-up and blocking hooks.</content>
public static partial class Wsock32
{
    /// <summary>Internal: migrates the WinSock configuration. Stub: returns 0.</summary>
    [Export]
    [Ordinal(24)]
    public static int MigrateWinsockConfiguration(uint a, uint b, uint c) => 0;

    /// <summary>Windows exit procedure (16-bit relic). Returns 1. Forwards to ws2_32!WEP, as on Windows.</summary>
    [Export]
    [Ordinal(500)]
    public static int WEP() => Ws2_32.WEP();

    /// <summary>Asynchronous gethostbyaddr. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetHostByAddr, as on Windows.</summary>
    [Export]
    [Ordinal(102)]
    public static uint WSAAsyncGetHostByAddr(uint hwnd, uint msg, uint addr, int len, int type, uint buf, int bufLen) => Ws2_32.WSAAsyncGetHostByAddr(hwnd, msg, addr, len, type, buf, bufLen);

    /// <summary>Asynchronous gethostbyname. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetHostByName, as on Windows.</summary>
    [Export]
    [Ordinal(103)]
    public static uint WSAAsyncGetHostByName(uint hwnd, uint msg, uint name, uint buf, int bufLen) => Ws2_32.WSAAsyncGetHostByName(hwnd, msg, name, buf, bufLen);

    /// <summary>Asynchronous getprotobyname. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetProtoByName, as on Windows.</summary>
    [Export]
    [Ordinal(105)]
    public static uint WSAAsyncGetProtoByName(uint hwnd, uint msg, uint name, uint buf, int bufLen) => Ws2_32.WSAAsyncGetProtoByName(hwnd, msg, name, buf, bufLen);

    /// <summary>Asynchronous getprotobynumber. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetProtoByNumber, as on Windows.</summary>
    [Export]
    [Ordinal(104)]
    public static uint WSAAsyncGetProtoByNumber(uint hwnd, uint msg, int number, uint buf, int bufLen) => Ws2_32.WSAAsyncGetProtoByNumber(hwnd, msg, number, buf, bufLen);

    /// <summary>Asynchronous getservbyname. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetServByName, as on Windows.</summary>
    [Export]
    [Ordinal(107)]
    public static uint WSAAsyncGetServByName(uint hwnd, uint msg, uint name, uint proto, uint buf, int bufLen) => Ws2_32.WSAAsyncGetServByName(hwnd, msg, name, proto, buf, bufLen);

    /// <summary>Asynchronous getservbyport. Stub: returns 0 (failure). Forwards to ws2_32!WSAAsyncGetServByPort, as on Windows.</summary>
    [Export]
    [Ordinal(106)]
    public static uint WSAAsyncGetServByPort(uint hwnd, uint msg, int port, uint proto, uint buf, int bufLen) => Ws2_32.WSAAsyncGetServByPort(hwnd, msg, port, proto, buf, bufLen);

    /// <summary>Requests window messages for socket events. Stub: returns SOCKET_ERROR. Forwards to ws2_32!WSAAsyncSelect, as on Windows.</summary>
    [Export]
    [Ordinal(101)]
    public static int WSAAsyncSelect(uint s, uint hwnd, uint msg, int events) => Ws2_32.WSAAsyncSelect(s, hwnd, msg, events);

    /// <summary>Cancels an asynchronous request. Stub: returns SOCKET_ERROR. Forwards to ws2_32!WSACancelAsyncRequest, as on Windows.</summary>
    [Export]
    [Ordinal(108)]
    public static int WSACancelAsyncRequest(uint handle) => Ws2_32.WSACancelAsyncRequest(handle);

    /// <summary>Cancels a blocking call (WinSock 1.1). Forwards to ws2_32!WSACancelBlockingCall, as on Windows.</summary>
    [Export]
    [Ordinal(113)]
    public static int WSACancelBlockingCall() => Ws2_32.WSACancelBlockingCall();

    /// <summary>Terminates the use of WinSock. Forwards to ws2_32!WSACleanup, as on Windows.</summary>
    [Export]
    [Ordinal(116)]
    public static int WSACleanup() => Ws2_32.WSACleanup();

    /// <summary>Returns the last WinSock error (the thread's last error value, as on Windows). Forwards to ws2_32!WSAGetLastError, as on Windows.</summary>
    [Export]
    [Ordinal(111)]
    public static uint WSAGetLastError() => Ws2_32.WSAGetLastError();

    /// <summary>Reports whether a blocking call is in progress (WinSock 1.1). Always FALSE. Forwards to ws2_32!WSAIsBlocking, as on Windows.</summary>
    [Export]
    [Ordinal(114)]
    public static bool WSAIsBlocking() => Ws2_32.WSAIsBlocking();

    /// <summary>Internal: sets the post routine. Stub: returns 0.</summary>
    [Export]
    [Ordinal(1000)]
    public static int WSApSetPostRoutine(uint fn) => 0;

    /// <summary>Installs a blocking hook (WinSock 1.1). Stub: returns NULL. Forwards to ws2_32!WSASetBlockingHook, as on Windows.</summary>
    [Export]
    [Ordinal(109)]
    public static uint WSASetBlockingHook(uint fn) => Ws2_32.WSASetBlockingHook(fn);

    /// <summary>Sets the last WinSock error. Forwards to ws2_32!WSASetLastError, as on Windows.</summary>
    [Export]
    [Ordinal(112)]
    public static void WSASetLastError(uint error) => Ws2_32.WSASetLastError(error);

    /// <summary>Initializes WinSock. Succeeds (reports version up to 2.2) so that programs can start; the network itself is not available. Forwards to ws2_32!WSAStartup, as on Windows.</summary>
    [Export]
    [Ordinal(115)]
    public static int WSAStartup(uint versionRequested, uint data) => Ws2_32.WSAStartup(versionRequested, data);

    /// <summary>Removes the blocking hook (WinSock 1.1). Forwards to ws2_32!WSAUnhookBlockingHook, as on Windows.</summary>
    [Export]
    [Ordinal(110)]
    public static int WSAUnhookBlockingHook() => Ws2_32.WSAUnhookBlockingHook();

    /// <summary>Helper behind the FD_ISSET macro. Forwards to ws2_32!__WSAFDIsSet, as on Windows.</summary>
    [Export]
    [Ordinal(151)]
    public static int __WSAFDIsSet(uint s, uint set) => Ws2_32.__WSAFDIsSet(s, set);
}
