using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ws2_32.dll: protocol enumeration and the name service.</content>
public static partial class Ws2_32
{
    /// <summary>WSAEnumProtocolsA, WSAEnumProtocolsW: enumerates the installed transport protocols. Stub: none are installed, returns 0.</summary>
    [ExportAnsiAndWide]
    public static int WSAEnumProtocols(uint protocols, uint buffer, uint pLength)
    {
        if (pLength == 0)
        {
            return SocketError(WSAEFAULT);
        }

        M.Write32(pLength, 0);
        return 0;
    }

    /// <summary>WSALookupServiceBeginA, WSALookupServiceBeginW: starts a name service query. Stub: no name service provider is available.</summary>
    [ExportAnsiAndWide]
    public static int WSALookupServiceBegin(uint restrictions, uint flags, uint pLookup) => SocketError(WSASERVICE_NOT_FOUND);

    /// <summary>Ends a name service query.</summary>
    [Export]
    public static int WSALookupServiceEnd(uint lookup) => 0;

    /// <summary>WSALookupServiceNextA, WSALookupServiceNextW: returns the next name service result. Stub: there are none.</summary>
    [ExportAnsiAndWide]
    public static int WSALookupServiceNext(uint lookup, uint flags, uint pLength, uint results) => SocketError(WSA_E_NO_MORE);
}
