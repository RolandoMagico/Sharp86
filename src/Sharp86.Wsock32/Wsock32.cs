using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>wsock32.dll (WinSock 1.1, forwards to ws2_32): sockets, address conversion and BSD functions.</summary>
[Dll("wsock32.dll")]
public static partial class Wsock32
{
    /// <summary>Accepts a connection. Stub: no sockets exist, returns INVALID_SOCKET. Forwards to ws2_32!accept, as on Windows.</summary>
    [Export]
    [Ordinal(1)]
    public static uint accept(uint s, uint addr, uint addrLen) => Ws2_32.accept(s, addr, addrLen);

    /// <summary>Accepts a connection and receives the first block of data. Stub: returns FALSE.</summary>
    [Export]
    [Ordinal(1141)]
    public static bool AcceptEx(uint listenSocket, uint acceptSocket, uint buf, uint recvLen, uint localLen, uint remoteLen, uint bytesReceived, uint overlapped) => FailB(Ws2_32.WSAENOTSOCK);

    /// <summary>Binds a socket to an address. Stub: returns SOCKET_ERROR. Forwards to ws2_32!bind, as on Windows.</summary>
    [Export]
    [Ordinal(2)]
    public static int bind(uint s, uint name, int nameLen) => Ws2_32.bind(s, name, nameLen);

    /// <summary>Closes a socket. Stub: returns SOCKET_ERROR (no sockets exist). Forwards to ws2_32!closesocket, as on Windows.</summary>
    [Export]
    [Ordinal(3)]
    public static int closesocket(uint s) => Ws2_32.closesocket(s);

    /// <summary>Connects a socket. Stub: returns SOCKET_ERROR. Forwards to ws2_32!connect, as on Windows.</summary>
    [Export]
    [Ordinal(4)]
    public static int connect(uint s, uint name, int nameLen) => Ws2_32.connect(s, name, nameLen);

    /// <summary>Parses the buffer filled by AcceptEx. Stub: returns null addresses.</summary>
    [Export]
    [Ordinal(1142)]
    public static void GetAcceptExSockaddrs(uint buf, uint recvLen, uint localLen, uint remoteLen, uint localAddr, uint localAddrLen, uint remoteAddr, uint remoteAddrLen)
    {
        foreach (var p in new[] { localAddr, localAddrLen, remoteAddr, remoteAddrLen })
        {
            if (p != 0)
            {
                M.Write32(p, 0);
            }
        }
    }

    /// <summary>Returns the peer address. Stub: returns SOCKET_ERROR. Forwards to ws2_32!getpeername, as on Windows.</summary>
    [Export]
    [Ordinal(5)]
    public static int getpeername(uint s, uint name, uint nameLen) => Ws2_32.getpeername(s, name, nameLen);

    /// <summary>Returns the local address. Stub: returns SOCKET_ERROR. Forwards to ws2_32!getsockname, as on Windows.</summary>
    [Export]
    [Ordinal(6)]
    public static int getsockname(uint s, uint name, uint nameLen) => Ws2_32.getsockname(s, name, nameLen);

    /// <summary>Reads a socket option. Stub: returns SOCKET_ERROR. Forwards to ws2_32!getsockopt, as on Windows.</summary>
    [Export]
    [Ordinal(7)]
    public static int getsockopt(uint s, int level, int optName, uint optVal, uint optLen) => Ws2_32.getsockopt(s, level, optName, optVal, optLen);

    /// <summary>Converts a 32-bit value from host to network byte order. Forwards to ws2_32!htonl, as on Windows.</summary>
    [Export]
    [Ordinal(8)]
    public static uint htonl(uint v) => Ws2_32.htonl(v);

    /// <summary>Converts a 16-bit value from host to network byte order. Forwards to ws2_32!htons, as on Windows.</summary>
    [Export]
    [Ordinal(9)]
    public static uint htons(uint v) => Ws2_32.htons(v);

    /// <summary>Converts a dotted IPv4 string into an address in network byte order. Forwards to ws2_32!inet_addr, as on Windows.</summary>
    [Export]
    [Ordinal(10)]
    public static uint inet_addr(uint cp) => Ws2_32.inet_addr(cp);

    /// <summary>Converts a dotted IPv4 string into a network number in host byte order.</summary>
    [Export]
    [Ordinal(1100)]
    public static uint inet_network(uint cp) => Ws2_32.ParseIPv4(A(cp)) is uint v ? System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v) : Ws2_32.INADDR_NONE;

    /// <summary>Converts an IPv4 address (network byte order) into a dotted string. Forwards to ws2_32!inet_ntoa, as on Windows.</summary>
    [Export]
    [Ordinal(11)]
    public static uint inet_ntoa(uint inAddr) => Ws2_32.inet_ntoa(inAddr);

    /// <summary>Controls the socket mode. Stub: returns SOCKET_ERROR. Forwards to ws2_32!ioctlsocket, as on Windows.</summary>
    [Export]
    [Ordinal(12)]
    public static int ioctlsocket(uint s, int cmd, uint argp) => Ws2_32.ioctlsocket(s, cmd, argp);

    /// <summary>Puts a socket into listening state. Stub: returns SOCKET_ERROR. Forwards to ws2_32!listen, as on Windows.</summary>
    [Export]
    [Ordinal(13)]
    public static int listen(uint s, int backlog) => Ws2_32.listen(s, backlog);

    /// <summary>Converts a 32-bit value from network to host byte order. Forwards to ws2_32!ntohl, as on Windows.</summary>
    [Export]
    [Ordinal(14)]
    public static uint ntohl(uint v) => Ws2_32.ntohl(v);

    /// <summary>Converts a 16-bit value from network to host byte order. Forwards to ws2_32!ntohs, as on Windows.</summary>
    [Export]
    [Ordinal(15)]
    public static uint ntohs(uint v) => Ws2_32.ntohs(v);

    /// <summary>Executes a remote command (BSD rcmd). Stub: returns INVALID_SOCKET.</summary>
    [Export]
    [Ordinal(1102)]
    public static uint rcmd(uint ahost, int port, uint locUser, uint remUser, uint cmd, uint fd2p) => Ws2_32.FailSocket(Ws2_32.WSAENETDOWN);

    /// <summary>Receives data. Stub: returns SOCKET_ERROR. Forwards to ws2_32!recv, as on Windows.</summary>
    [Export]
    [Ordinal(16)]
    public static int recv(uint s, uint buf, int len, int flags) => Ws2_32.recv(s, buf, len, flags);

    /// <summary>Receives a datagram. Stub: returns SOCKET_ERROR. Forwards to ws2_32!recvfrom, as on Windows.</summary>
    [Export]
    [Ordinal(17)]
    public static int recvfrom(uint s, uint buf, int len, int flags, uint from, uint fromLen) => Ws2_32.recvfrom(s, buf, len, flags, from, fromLen);

    /// <summary>Executes a remote command (BSD rexec). Stub: returns INVALID_SOCKET.</summary>
    [Export]
    [Ordinal(1103)]
    public static uint rexec(uint ahost, int port, uint user, uint passwd, uint cmd, uint fd2p) => Ws2_32.FailSocket(Ws2_32.WSAENETDOWN);

    /// <summary>Creates a socket with a privileged port. Stub: returns INVALID_SOCKET.</summary>
    [Export]
    [Ordinal(1104)]
    public static uint rresvport(uint port) => Ws2_32.FailSocket(Ws2_32.WSAENETDOWN);

    /// <summary>Waits for socket readiness. Stub: no socket ever becomes ready, returns 0 after the timeout. Forwards to ws2_32!select, as on Windows.</summary>
    [Export]
    [Ordinal(18)]
    public static int select(int nfds, uint readFds, uint writeFds, uint exceptFds, uint timeout) => Ws2_32.select(nfds, readFds, writeFds, exceptFds, timeout);

    /// <summary>Sends data. Stub: returns SOCKET_ERROR. Forwards to ws2_32!send, as on Windows.</summary>
    [Export]
    [Ordinal(19)]
    public static int send(uint s, uint buf, int len, int flags) => Ws2_32.send(s, buf, len, flags);

    /// <summary>Sends a datagram. Stub: returns SOCKET_ERROR. Forwards to ws2_32!sendto, as on Windows.</summary>
    [Export]
    [Ordinal(20)]
    public static int sendto(uint s, uint buf, int len, int flags, uint to, int toLen) => Ws2_32.sendto(s, buf, len, flags, to, toLen);

    /// <summary>Sets a socket option. Stub: returns SOCKET_ERROR. Forwards to ws2_32!setsockopt, as on Windows.</summary>
    [Export]
    [Ordinal(21)]
    public static int setsockopt(uint s, int level, int optName, uint optVal, int optLen) => Ws2_32.setsockopt(s, level, optName, optVal, optLen);

    /// <summary>Shuts down a connection. Stub: returns SOCKET_ERROR. Forwards to ws2_32!shutdown, as on Windows.</summary>
    [Export]
    [Ordinal(22)]
    public static int shutdown(uint s, int how) => Ws2_32.shutdown(s, how);

    /// <summary>Creates a socket. Stub: the network is reported as down (WSAENETDOWN), returns INVALID_SOCKET. Forwards to ws2_32!socket, as on Windows.</summary>
    [Export]
    [Ordinal(23)]
    public static uint socket(int af, int type, int protocol) => Ws2_32.socket(af, type, protocol);

    /// <summary>Prints the last WinSock error to stderr.</summary>
    [Export]
    [Ordinal(1108)]
    public static void s_perror(uint msg) => E.Console.WriteText(true, (msg != 0 ? A(msg) + ": " : string.Empty) + $"WinSock error {E.LastError}\n");

    /// <summary>Sends a file over a socket. Stub: returns FALSE.</summary>
    [Export]
    [Ordinal(1140)]
    public static bool TransmitFile(uint s, uint file, uint bytes, uint bytesPerSend, uint overlapped, uint buffers, uint flags) => FailB(Ws2_32.WSAENOTSOCK);

    /// <summary>Microsoft extension of recv. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1107)]
    public static int WSARecvEx(uint s, uint buf, int len, uint flags) => Ws2_32.SocketError(Ws2_32.WSAENOTSOCK);
}
