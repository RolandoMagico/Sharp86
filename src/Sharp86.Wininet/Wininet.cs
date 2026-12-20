using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>wininet.dll (HTTP client: offline).</summary>
[Dll("wininet.dll")]
public static partial class Wininet
{
    public const uint ERROR_INTERNET_NAME_NOT_RESOLVED = 12007;
    public const uint ERROR_INTERNET_CANNOT_CONNECT = 12029;
    public const uint ERROR_INTERNET_INCORRECT_HANDLE_TYPE = 12018;

    public static uint NewHandle(string kind, string host = "") => E.Handles.Add(new InternetHandle { Kind = kind, Host = host });

    public static void Trace(string s)
    {
        if (E.Options.Trace)
        {
            E.Log("[wininet] " + s);
        }
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>HttpOpenRequestA, HttpOpenRequestW: creates an HTTP request handle.</summary>
    [ExportAnsiAndWide]
    public static uint HttpOpenRequest(uint connection, uint verb, uint objectName, uint version, uint referrer, uint acceptTypes, uint flags, uint context)
    {
        if (E.Handles.Get(connection) is not InternetHandle c)
        {
            return Fail(6);
        }

        return NewHandle("request", c.Host);
    }

    /// <summary>HttpQueryInfoA, HttpQueryInfoW: returns response headers (there is no response: ERROR_HTTP_HEADER_NOT_FOUND).</summary>
    [ExportAnsiAndWide]
    public static bool HttpQueryInfo(uint request, uint level, uint buf, uint pLength, uint pIndex) => FailB(12150);

    /// <summary>HttpSendRequestA, HttpSendRequestW: sends an HTTP request. There is no network: ERROR_INTERNET_NAME_NOT_RESOLVED.</summary>
    [ExportAnsiAndWide]
    public static bool HttpSendRequest(uint request, uint headers, uint headersLength, uint optional, uint optionalLength)
    {
        string host = E.Handles.Get(request) is InternetHandle r ? r.Host : "?";
        Trace($"HttpSendRequest to {host} -> ERROR_INTERNET_NAME_NOT_RESOLVED (network not available)");
        return FailB(ERROR_INTERNET_NAME_NOT_RESOLVED);
    }

    /// <summary>InternetCheckConnectionA, InternetCheckConnectionW: checks whether a URL is reachable (no).</summary>
    [ExportAnsiAndWide]
    public static bool InternetCheckConnection(uint url, uint flags, uint reserved) => FailB(ERROR_INTERNET_CANNOT_CONNECT);

    /// <summary>Closes an internet handle.</summary>
    [Export]
    public static bool InternetCloseHandle(uint handle) => E.Handles.Get(handle) is InternetHandle && E.Handles.Close(handle);

    /// <summary>InternetConnectA, InternetConnectW: creates a connection handle (no data is sent until a request).</summary>
    [ExportAnsiAndWide]
    public static uint InternetConnect(uint session, uint server, uint port, uint user, uint password, uint service, uint flags, uint context, bool wide)
    {
        if (E.Handles.Get(session) is not InternetHandle)
        {
            return Fail(6);
        }

        return NewHandle("connection", Utf16OrAnsi(server, wide));
    }

    /// <summary>Reports whether the computer is online (no).</summary>
    [Export]
    public static bool InternetGetConnectedState(uint pFlags, uint reserved)
    {
        if (pFlags != 0)
        {
            M.Write32(pFlags, 0x20); // INTERNET_CONNECTION_OFFLINE
        }

        return false;
    }

    /// <summary>InternetOpenA, InternetOpenW: opens an internet session (works; connections then fail because there is no network).</summary>
    [ExportAnsiAndWide]
    public static uint InternetOpen(uint agent, uint access, uint proxy, uint bypass, uint flags) => NewHandle("session");

    /// <summary>InternetOpenUrlA, InternetOpenUrlW: opens a URL. There is no network: NULL with ERROR_INTERNET_NAME_NOT_RESOLVED.</summary>
    [ExportAnsiAndWide]
    public static uint InternetOpenUrl(uint session, uint url, uint headers, uint headersLength, uint flags, uint context, bool wide)
    {
        Trace($"InternetOpenUrl({Utf16OrAnsi(url, wide)}) -> NULL (network not available)");
        return Fail(ERROR_INTERNET_NAME_NOT_RESOLVED);
    }

    /// <summary>Reads response data (there is never a response).</summary>
    [Export]
    public static bool InternetReadFile(uint handle, uint buf, uint size, uint pRead)
    {
        if (pRead != 0)
        {
            M.Write32(pRead, 0);
        }

        return FailB(ERROR_INTERNET_INCORRECT_HANDLE_TYPE);
    }

    /// <summary>InternetSetOptionA, InternetSetOptionW: sets an internet option (accepted).</summary>
    [ExportAnsiAndWide]
    public static bool InternetSetOption(uint handle, uint option, uint buf, uint length) => true;

    /// <summary>An internet handle (session, connection or request).</summary>
    public sealed class InternetHandle
    {
        public string Kind = string.Empty;
        public string Host = string.Empty;
    }
}
