using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Sends an HTTP request. There is no network: ERROR_INTERNET_NAME_NOT_RESOLVED.</summary>
[Dll("wininet.dll")]
public static class HttpSendRequestA
{
    public static bool Call(uint request, uint headers, uint headersLength, uint optional, uint optionalLength)
    {
        string host = E.Handles.Get(request) is InternetHandle r ? r.Host : "?";
        Trace($"HttpSendRequest to {host} -> ERROR_INTERNET_NAME_NOT_RESOLVED (network not available)");
        return FailB(ERROR_INTERNET_NAME_NOT_RESOLVED);
    }
}
