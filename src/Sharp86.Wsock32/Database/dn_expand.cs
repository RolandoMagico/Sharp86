using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Expands a compressed DNS name. Stub: returns -1.</summary>
[Dll("wsock32.dll"), Ordinal(1106)]
public static class dn_expand
{
    public static int Call(uint msg, uint eomOrig, uint compDn, uint expDn, int length) => -1;
}
