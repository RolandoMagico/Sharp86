using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>ws2_32.dll: sockets (no network: calls fail like on a disconnected machine).</summary>
public static partial class Ws2_32
{
    /// <summary>Accepts a connection. Stub: no sockets exist, returns INVALID_SOCKET.</summary>
    [Export]
    [Ordinal(1)]
    public static uint accept(uint s, uint addr, uint addrLen) => FailSocket(WSAENOTSOCK);

    /// <summary>Binds a socket to an address. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(2)]
    public static int bind(uint s, uint name, int nameLen) => SocketError(WSAENOTSOCK);

    /// <summary>Closes a socket. Stub: returns SOCKET_ERROR (no sockets exist).</summary>
    [Export]
    [Ordinal(3)]
    public static int closesocket(uint s) => SocketError(WSAENOTSOCK);

    /// <summary>Connects a socket. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(4)]
    public static int connect(uint s, uint name, int nameLen) => SocketError(WSAENOTSOCK);

    /// <summary>Returns the peer address. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(5)]
    public static int getpeername(uint s, uint name, uint nameLen) => SocketError(WSAENOTSOCK);

    /// <summary>Returns the local address. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(6)]
    public static int getsockname(uint s, uint name, uint nameLen) => SocketError(WSAENOTSOCK);

    /// <summary>Reads a socket option. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(7)]
    public static int getsockopt(uint s, int level, int optName, uint optVal, uint optLen) => SocketError(WSAENOTSOCK);

    /// <summary>Controls the socket mode. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(10)]
    public static int ioctlsocket(uint s, int cmd, uint argp) => SocketError(WSAENOTSOCK);

    /// <summary>Puts a socket into listening state. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(13)]
    public static int listen(uint s, int backlog) => SocketError(WSAENOTSOCK);

    /// <summary>Receives data. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(16)]
    public static int recv(uint s, uint buf, int len, int flags) => SocketError(WSAENOTSOCK);

    /// <summary>Receives a datagram. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(17)]
    public static int recvfrom(uint s, uint buf, int len, int flags, uint from, uint fromLen) => SocketError(WSAENOTSOCK);

    /// <summary>Waits for socket readiness. Stub: no socket ever becomes ready, returns 0 after the timeout.</summary>
    [Export]
    [Ordinal(18)]
    public static int select(int nfds, uint readFds, uint writeFds, uint exceptFds, uint timeout)
    {
        // No sockets can ever become ready: clear the sets and wait for the timeout.
        foreach (var set in new[] { readFds, writeFds, exceptFds })
        {
            if (set != 0)
            {
                M.Write32(set, 0);
            }
        }

        if (timeout != 0)
        {
            long ms = (M.Read32(timeout) * 1000L) + (M.Read32(timeout + 4) / 1000);
            E.Console.Flush();
            Thread.Sleep((int)Math.Min(ms, int.MaxValue));
        }

        return 0;
    }

    /// <summary>Sends data. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(19)]
    public static int send(uint s, uint buf, int len, int flags) => SocketError(WSAENOTSOCK);

    /// <summary>Sends a datagram. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(20)]
    public static int sendto(uint s, uint buf, int len, int flags, uint to, int toLen) => SocketError(WSAENOTSOCK);

    /// <summary>Sets a socket option. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(21)]
    public static int setsockopt(uint s, int level, int optName, uint optVal, int optLen) => SocketError(WSAENOTSOCK);

    /// <summary>Shuts down a connection. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(22)]
    public static int shutdown(uint s, int how) => SocketError(WSAENOTSOCK);

    /// <summary>Creates a socket. Stub: the network is reported as down (WSAENETDOWN), returns INVALID_SOCKET.</summary>
    [Export]
    [Ordinal(23)]
    public static uint socket(int af, int type, int protocol)
    {
        Trace($"socket(af={af}, type={type}, protocol={protocol}) -> INVALID_SOCKET (network not available)");
        return FailSocket(WSAENETDOWN);
    }

    /// <summary>Accepts a connection with a condition function. Stub: returns INVALID_SOCKET.</summary>
    [Export]
    public static uint WSAAccept(uint s, uint addr, uint addrLen, uint condition, uint data) => FailSocket(WSAENOTSOCK);

    /// <summary>Connects a socket (WinSock 2). Stub: returns SOCKET_ERROR.</summary>
    [Export]
    public static int WSAConnect(uint s, uint name, int nameLen, uint callerData, uint calleeData, uint sqos, uint gqos) => SocketError(WSAENOTSOCK);

    /// <summary>Connects to a host by name. Stub: returns FALSE.</summary>
    [Export]
    public static bool WSAConnectByNameA(uint s, uint node, uint service, uint localLen, uint local, uint remoteLen, uint remote, uint timeout, uint reserved) => FailB(WSAENOTSOCK);

    /// <summary>Connects to a host by name. Stub: returns FALSE.</summary>
    [Export]
    public static bool WSAConnectByNameW(uint s, uint node, uint service, uint localLen, uint local, uint remoteLen, uint remote, uint timeout, uint reserved) => FailB(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSADuplicateSocketA(uint s, uint processId, uint protocolInfo) => SocketError(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSADuplicateSocketW(uint s, uint processId, uint protocolInfo) => SocketError(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSAEnumNetworkEvents(uint s, uint ev, uint networkEvents) => SocketError(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSAEventSelect(uint s, uint ev, int events) => SocketError(WSAENOTSOCK);

    /// <summary>Returns the result of an overlapped operation. Stub: returns FALSE.</summary>
    [Export]
    public static bool WSAGetOverlappedResult(uint s, uint overlapped, uint pTransfer, bool wait, uint pFlags) => FailB(WSAENOTSOCK);

    /// <summary>Returns quality-of-service parameters. Stub: returns FALSE.</summary>
    [Export]
    public static bool WSAGetQOSByName(uint s, uint name, uint qos) => FailB(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSAIoctl(uint s, uint code, uint inBuf, uint inLen, uint outBuf, uint outLen, uint pReturned, uint overlapped, uint completion) => SocketError(WSAENOTSOCK);

    /// <summary>Joins a multipoint session. Stub: returns INVALID_SOCKET.</summary>
    [Export]
    public static uint WSAJoinLeaf(uint s, uint name, int nameLen, uint callerData, uint calleeData, uint sqos, uint gqos, uint flags) => FailSocket(WSAENOTSOCK);

    /// <summary>Waits for socket events (poll). Stub: every valid descriptor reports POLLNVAL.</summary>
    [Export]
    public static int WSAPoll(uint fds, uint count, int timeout)
    {
        // WSAPOLLFD: SOCKET fd; SHORT events; SHORT revents. No socket is valid, so every entry reports POLLNVAL.
        const ushort POLLNVAL = 0x20;
        int n = 0;
        for (uint i = 0; i < count; i++)
        {
            uint fd = M.Read32(fds + (i * 8));
            ushort revents = fd == INVALID_SOCKET ? (ushort)0 : POLLNVAL;
            M.Write16(fds + (i * 8) + 6, revents);
            if (revents != 0)
            {
                n++;
            }
        }

        return n;
    }

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSARecv(uint s, uint buffers, uint count, uint pReceived, uint pFlags, uint overlapped, uint completion) => SocketError(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSARecvDisconnect(uint s, uint data) => SocketError(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSARecvFrom(uint s, uint buffers, uint count, uint pReceived, uint pFlags, uint from, uint fromLen, uint overlapped, uint completion) => SocketError(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSASend(uint s, uint buffers, uint count, uint pSent, uint flags, uint overlapped, uint completion) => SocketError(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSASendDisconnect(uint s, uint data) => SocketError(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSASendMsg(uint s, uint msg, uint flags, uint pSent, uint overlapped, uint completion) => SocketError(WSAENOTSOCK);

    /// <summary>Stub: no socket can exist, returns SOCKET_ERROR (WSAENOTSOCK).</summary>
    [Export]
    public static int WSASendTo(uint s, uint buffers, uint count, uint pSent, uint flags, uint to, int toLen, uint overlapped, uint completion) => SocketError(WSAENOTSOCK);

    /// <summary>Creates a socket (WinSock 2). Stub: the network is reported as down (WSAENETDOWN).</summary>
    [Export]
    public static uint WSASocketA(int af, int type, int protocol, uint protocolInfo, uint group, uint flags)
    {
        Trace($"WSASocket(af={af}, type={type}, protocol={protocol}) -> INVALID_SOCKET (network not available)");
        return FailSocket(WSAENETDOWN);
    }

    /// <summary>Creates a socket (WinSock 2). Stub: the network is reported as down (WSAENETDOWN).</summary>
    [Export]
    public static uint WSASocketW(int af, int type, int protocol, uint protocolInfo, uint group, uint flags) => WSASocketA(af, type, protocol, protocolInfo, group, flags);
}
