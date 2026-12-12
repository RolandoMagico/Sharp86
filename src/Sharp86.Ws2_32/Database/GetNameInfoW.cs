using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Converts a sockaddr into host and service names (UTF-16).</summary>
[Dll("ws2_32.dll")]
public static class GetNameInfoW
{
    public static uint Call(uint sa, uint saLength, uint host, uint hostLength, uint serv, uint servLength, uint flags) => GetNameInfoCore(sa, saLength, host, hostLength, serv, servLength, flags, true);
}
