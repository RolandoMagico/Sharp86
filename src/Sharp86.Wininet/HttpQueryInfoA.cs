using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Returns response headers (there is no response: ERROR_HTTP_HEADER_NOT_FOUND).</summary>
[Dll("wininet.dll")]
public static class HttpQueryInfoA
{
    public static bool Call(uint request, uint level, uint buf, uint pLength, uint pIndex) => FailB(12150);
}
