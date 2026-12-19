using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ws2_32.dll: protocol enumeration and the name service.</content>
public static partial class Ws2_32
{
    /// <summary>Enumerates the installed transport protocols. Stub: none are installed, returns 0.</summary>
    [Export]
    public static int WSAEnumProtocolsA(uint protocols, uint buffer, uint pLength)
    {
        if (pLength == 0)
        {
            return SocketError(WSAEFAULT);
        }

        M.Write32(pLength, 0);
        return 0;
    }

    /// <summary>Enumerates the installed transport protocols. Stub: none are installed, returns 0.</summary>
    [Export]
    public static int WSAEnumProtocolsW(uint protocols, uint buffer, uint pLength)
    {
        if (pLength == 0)
        {
            return SocketError(WSAEFAULT);
        }

        M.Write32(pLength, 0);
        return 0;
    }

    /// <summary>Starts a name service query. Stub: no name service provider is available.</summary>
    [Export]
    public static int WSALookupServiceBeginA(uint restrictions, uint flags, uint pLookup) => SocketError(WSASERVICE_NOT_FOUND);

    /// <summary>Starts a name service query. Stub: no name service provider is available.</summary>
    [Export]
    public static int WSALookupServiceBeginW(uint restrictions, uint flags, uint pLookup) => SocketError(WSASERVICE_NOT_FOUND);

    /// <summary>Ends a name service query.</summary>
    [Export]
    public static int WSALookupServiceEnd(uint lookup) => 0;

    /// <summary>Returns the next name service result. Stub: there are none.</summary>
    [Export]
    public static int WSALookupServiceNextA(uint lookup, uint flags, uint pLength, uint results) => SocketError(WSA_E_NO_MORE);

    /// <summary>Returns the next name service result. Stub: there are none.</summary>
    [Export]
    public static int WSALookupServiceNextW(uint lookup, uint flags, uint pLength, uint results) => SocketError(WSA_E_NO_MORE);
}
