using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Wininet;

/// <summary>Internet handles and error codes (no exports).</summary>
public static partial class WininetShared
{
    public const uint ERROR_INTERNET_NAME_NOT_RESOLVED = 12007, ERROR_INTERNET_CANNOT_CONNECT = 12029, ERROR_INTERNET_INCORRECT_HANDLE_TYPE = 12018;

    /// <summary>An internet handle (session, connection or request).</summary>
    public sealed class InternetHandle { public string Kind = ""; public string Host = ""; }

    public static uint NewHandle(string kind, string host = "") => E.Handles.Add(new InternetHandle { Kind = kind, Host = host });

    public static void Trace(string s) { if (E.Options.Trace) E.Log("[wininet] " + s); }
}
