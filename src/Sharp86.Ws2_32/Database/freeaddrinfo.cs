using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Frees a list returned by getaddrinfo.</summary>
[Dll("ws2_32.dll")]
public static class freeaddrinfo
{
    public static void Call(uint ai) => FreeAddrInfoCore(ai);
}
