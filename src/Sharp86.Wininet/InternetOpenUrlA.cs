using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Opens a URL. There is no network: NULL with ERROR_INTERNET_NAME_NOT_RESOLVED.</summary>
[Dll("wininet.dll")]
public static class InternetOpenUrlA
{
    public static uint Call(uint session, uint url, uint headers, uint headersLength, uint flags, uint context)
    {
        Trace($"InternetOpenUrl(A(url)) -> NULL (network not available)");
        return Fail(ERROR_INTERNET_NAME_NOT_RESOLVED);
    }
}
