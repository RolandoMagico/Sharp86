using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>wsock32.dll: hosts, services, protocols and the name service.</summary>
public static partial class Wsock32
{
    /// <summary>Expands a compressed DNS name. Stub: returns -1.</summary>
    [Export]
    [Ordinal(1106)]
    public static int dn_expand(uint msg, uint eomOrig, uint compDn, uint expDn, int length) => -1;

    /// <summary>Enumerates the installed protocols. Forwards to ws2_32!WSAEnumProtocolsA.</summary>
    [Export]
    [Ordinal(1111)]
    public static int EnumProtocolsA(uint protocols, uint buffer, uint bufferLength) => Ws2_32.WSAEnumProtocolsA(protocols, buffer, bufferLength);

    /// <summary>Enumerates the installed protocols. Forwards to ws2_32!WSAEnumProtocolsW.</summary>
    [Export]
    [Ordinal(1112)]
    public static int EnumProtocolsW(uint protocols, uint buffer, uint bufferLength) => Ws2_32.WSAEnumProtocolsW(protocols, buffer, bufferLength);

    /// <summary>Resolves a service address. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1109)]
    public static int GetAddressByNameA(uint nameSpace, uint serviceType, uint serviceName, uint protocols, uint resolution, uint asyncInfo, uint csaddrBuffer, uint bufferLength, uint aliasBuffer, uint aliasBufferLength) => Ws2_32.SocketError(Ws2_32.WSAENETDOWN);

    /// <summary>Resolves a service address. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1110)]
    public static int GetAddressByNameW(uint nameSpace, uint serviceType, uint serviceName, uint protocols, uint resolution, uint asyncInfo, uint csaddrBuffer, uint bufferLength, uint aliasBuffer, uint aliasBufferLength) => Ws2_32.SocketError(Ws2_32.WSAENETDOWN);

    /// <summary>Looks up a host by address. Stub: returns NULL (WSAHOST_NOT_FOUND). Forwards to ws2_32!gethostbyaddr, as on Windows.</summary>
    [Export]
    [Ordinal(51)]
    public static uint gethostbyaddr(uint addr, int len, int type) => Ws2_32.gethostbyaddr(addr, len, type);

    /// <summary>Looks up a host by name. Stub: returns NULL (WSAHOST_NOT_FOUND). Forwards to ws2_32!gethostbyname, as on Windows.</summary>
    [Export]
    [Ordinal(52)]
    public static uint gethostbyname(uint name) => Ws2_32.gethostbyname(name);

    /// <summary>Returns the local host name (the Mac's host name). Forwards to ws2_32!gethostname, as on Windows.</summary>
    [Export]
    [Ordinal(57)]
    public static int gethostname(uint name, int nameLen) => Ws2_32.gethostname(name, nameLen);

    /// <summary>Returns the name of a service type. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1115)]
    public static int GetNameByTypeA(uint serviceType, uint serviceName, int nameLength) => Ws2_32.SocketError(Ws2_32.WSANO_DATA);

    /// <summary>Returns the name of a service type. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1116)]
    public static int GetNameByTypeW(uint serviceType, uint serviceName, int nameLength) => Ws2_32.SocketError(Ws2_32.WSANO_DATA);

    /// <summary>Looks up a network by name. Stub: returns NULL.</summary>
    [Export]
    [Ordinal(1101)]
    public static uint getnetbyname(uint name) => Ws2_32.FailNull(Ws2_32.WSANO_DATA);

    /// <summary>Looks up a protocol by name. Stub: returns NULL. Forwards to ws2_32!getprotobyname, as on Windows.</summary>
    [Export]
    [Ordinal(53)]
    public static uint getprotobyname(uint name) => Ws2_32.getprotobyname(name);

    /// <summary>Looks up a protocol by number. Stub: returns NULL. Forwards to ws2_32!getprotobynumber, as on Windows.</summary>
    [Export]
    [Ordinal(54)]
    public static uint getprotobynumber(int number) => Ws2_32.getprotobynumber(number);

    /// <summary>Looks up a service by name. Stub: returns NULL. Forwards to ws2_32!getservbyname, as on Windows.</summary>
    [Export]
    [Ordinal(55)]
    public static uint getservbyname(uint name, uint proto) => Ws2_32.getservbyname(name, proto);

    /// <summary>Looks up a service by port. Stub: returns NULL. Forwards to ws2_32!getservbyport, as on Windows.</summary>
    [Export]
    [Ordinal(56)]
    public static uint getservbyport(int port, uint proto) => Ws2_32.getservbyport(port, proto);

    /// <summary>Queries a service. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1119)]
    public static int GetServiceA(uint nameSpace, uint guid, uint serviceName, uint properties, uint buffer, uint bufferSize, uint asyncInfo) => Ws2_32.SocketError(Ws2_32.WSANO_DATA);

    /// <summary>Queries a service. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1120)]
    public static int GetServiceW(uint nameSpace, uint guid, uint serviceName, uint properties, uint buffer, uint bufferSize, uint asyncInfo) => Ws2_32.SocketError(Ws2_32.WSANO_DATA);

    /// <summary>Returns the GUID of a service type. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1113)]
    public static int GetTypeByNameA(uint serviceName, uint serviceType) => Ws2_32.SocketError(Ws2_32.WSANO_DATA);

    /// <summary>Returns the GUID of a service type. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1114)]
    public static int GetTypeByNameW(uint serviceName, uint serviceType) => Ws2_32.SocketError(Ws2_32.WSANO_DATA);

    /// <summary>Loads the name space providers. Stub: none, returns 0.</summary>
    [Export]
    [Ordinal(1130)]
    public static int NPLoadNameSpaces(uint version, uint buffer, uint bufferLength)
    {
        if (bufferLength != 0)
        {
            M.Write32(bufferLength, 0);
        }

        return 0;
    }

    /// <summary>Sets the host name. Stub: returns SOCKET_ERROR (WSAEACCES).</summary>
    [Export]
    [Ordinal(1105)]
    public static int sethostname(uint name, int len) => Ws2_32.SocketError(Ws2_32.WSAEACCES);

    /// <summary>Registers a service. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1117)]
    public static int SetServiceA(uint nameSpace, uint operation, uint flags, uint serviceInfo, uint asyncInfo, uint statusFlags) => Ws2_32.SocketError(Ws2_32.WSAENETDOWN);

    /// <summary>Registers a service. Stub: returns SOCKET_ERROR.</summary>
    [Export]
    [Ordinal(1118)]
    public static int SetServiceW(uint nameSpace, uint operation, uint flags, uint serviceInfo, uint asyncInfo, uint statusFlags) => Ws2_32.SocketError(Ws2_32.WSAENETDOWN);
}
