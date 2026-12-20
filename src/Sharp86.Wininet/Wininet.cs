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

    /// <summary>Creates an HTTP request handle.</summary>
    [Export]
    public static uint HttpOpenRequestA(uint connection, uint verb, uint objectName, uint version, uint referrer, uint acceptTypes, uint flags, uint context)
    {
        if (E.Handles.Get(connection) is not InternetHandle c)
        {
            return Fail(6);
        }

        return NewHandle("request", c.Host);
    }

    /// <summary>Creates an HTTP request handle.</summary>
    [Export]
    public static uint HttpOpenRequestW(uint connection, uint verb, uint objectName, uint version, uint referrer, uint acceptTypes, uint flags, uint context)
    {
        if (E.Handles.Get(connection) is not InternetHandle c)
        {
            return Fail(6);
        }

        return NewHandle("request", c.Host);
    }

    /// <summary>Returns response headers (there is no response: ERROR_HTTP_HEADER_NOT_FOUND).</summary>
    [Export]
    public static bool HttpQueryInfoA(uint request, uint level, uint buf, uint pLength, uint pIndex) => FailB(12150);

    /// <summary>Returns response headers (there is no response: ERROR_HTTP_HEADER_NOT_FOUND).</summary>
    [Export]
    public static bool HttpQueryInfoW(uint request, uint level, uint buf, uint pLength, uint pIndex) => FailB(12150);

    /// <summary>Sends an HTTP request. There is no network: ERROR_INTERNET_NAME_NOT_RESOLVED.</summary>
    [Export]
    public static bool HttpSendRequestA(uint request, uint headers, uint headersLength, uint optional, uint optionalLength)
    {
        string host = E.Handles.Get(request) is InternetHandle r ? r.Host : "?";
        Trace($"HttpSendRequest to {host} -> ERROR_INTERNET_NAME_NOT_RESOLVED (network not available)");
        return FailB(ERROR_INTERNET_NAME_NOT_RESOLVED);
    }

    /// <summary>Sends an HTTP request. There is no network: ERROR_INTERNET_NAME_NOT_RESOLVED.</summary>
    [Export]
    public static bool HttpSendRequestW(uint request, uint headers, uint headersLength, uint optional, uint optionalLength)
    {
        string host = E.Handles.Get(request) is InternetHandle r ? r.Host : "?";
        Trace($"HttpSendRequest to {host} -> ERROR_INTERNET_NAME_NOT_RESOLVED (network not available)");
        return FailB(ERROR_INTERNET_NAME_NOT_RESOLVED);
    }

    /// <summary>Checks whether a URL is reachable (no).</summary>
    [Export]
    public static bool InternetCheckConnectionA(uint url, uint flags, uint reserved) => FailB(ERROR_INTERNET_CANNOT_CONNECT);

    /// <summary>Checks whether a URL is reachable (no).</summary>
    [Export]
    public static bool InternetCheckConnectionW(uint url, uint flags, uint reserved) => FailB(ERROR_INTERNET_CANNOT_CONNECT);

    /// <summary>Closes an internet handle.</summary>
    [Export]
    public static bool InternetCloseHandle(uint handle) => E.Handles.Get(handle) is InternetHandle && E.Handles.Close(handle);

    /// <summary>Creates a connection handle (no data is sent until a request).</summary>
    [Export]
    public static uint InternetConnectA(uint session, uint server, uint port, uint user, uint password, uint service, uint flags, uint context)
    {
        if (E.Handles.Get(session) is not InternetHandle)
        {
            return Fail(6);
        }

        return NewHandle("connection", A(server));
    }

    /// <summary>Creates a connection handle (no data is sent until a request).</summary>
    [Export]
    public static uint InternetConnectW(uint session, uint server, uint port, uint user, uint password, uint service, uint flags, uint context)
    {
        if (E.Handles.Get(session) is not InternetHandle)
        {
            return Fail(6);
        }

        return NewHandle("connection", U(server));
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

    /// <summary>Opens an internet session (works; connections then fail because there is no network).</summary>
    [Export]
    public static uint InternetOpenA(uint agent, uint access, uint proxy, uint bypass, uint flags) => NewHandle("session");

    /// <summary>Opens a URL. There is no network: NULL with ERROR_INTERNET_NAME_NOT_RESOLVED.</summary>
    [Export]
    public static uint InternetOpenUrlA(uint session, uint url, uint headers, uint headersLength, uint flags, uint context)
    {
        Trace($"InternetOpenUrl(A(url)) -> NULL (network not available)");
        return Fail(ERROR_INTERNET_NAME_NOT_RESOLVED);
    }

    /// <summary>Opens a URL. There is no network: NULL with ERROR_INTERNET_NAME_NOT_RESOLVED.</summary>
    [Export]
    public static uint InternetOpenUrlW(uint session, uint url, uint headers, uint headersLength, uint flags, uint context)
    {
        Trace($"InternetOpenUrl(U(url)) -> NULL (network not available)");
        return Fail(ERROR_INTERNET_NAME_NOT_RESOLVED);
    }

    /// <summary>Opens an internet session (works; connections then fail because there is no network).</summary>
    [Export]
    public static uint InternetOpenW(uint agent, uint access, uint proxy, uint bypass, uint flags) => NewHandle("session");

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

    /// <summary>Sets an internet option (accepted).</summary>
    [Export]
    public static bool InternetSetOptionA(uint handle, uint option, uint buf, uint length) => true;

    /// <summary>Sets an internet option (accepted).</summary>
    [Export]
    public static bool InternetSetOptionW(uint handle, uint option, uint buf, uint length) => true;

    /// <summary>An internet handle (session, connection or request).</summary>
    public sealed class InternetHandle
    {
        public string Kind = string.Empty;
        public string Host = string.Empty;
    }
}
