using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Ends a name service query.</summary>
[Dll("ws2_32.dll")]
public static class WSALookupServiceEnd
{
    public static int Call(uint lookup) => 0;
}
