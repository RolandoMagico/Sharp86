using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Checks whether a URL is reachable (no).</summary>
[Dll("wininet.dll")]
public static class InternetCheckConnectionA
{
    public static bool Call(uint url, uint flags, uint reserved) => FailB(ERROR_INTERNET_CANNOT_CONNECT);
}
