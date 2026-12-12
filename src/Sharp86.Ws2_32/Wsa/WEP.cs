using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Windows exit procedure (16-bit relic). Returns 1.</summary>
[Dll("ws2_32.dll"), Ordinal(500)]
public static class WEP
{
    public static int Call() => 1;
}
