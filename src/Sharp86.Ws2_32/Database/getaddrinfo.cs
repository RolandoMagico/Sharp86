using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Resolves host and service names. Works for numeric addresses, "localhost", the own host name and well-known services; other host names fail (WSAHOST_NOT_FOUND) because there is no network.</summary>
[Dll("ws2_32.dll")]
public static class getaddrinfo
{
    public static uint Call(uint node, uint service, uint hints, uint ppResult) => GetAddrInfoCore(node == 0 ? null : A(node), service == 0 ? null : A(service), hints, ppResult, false);
}
