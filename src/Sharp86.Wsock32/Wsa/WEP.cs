using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Windows exit procedure (16-bit relic). Returns 1. Forwards to ws2_32!WEP, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(500)]
public static class WEP
{
    public static int Call() => Sharp86.Ws2_32.WEP.Call();
}
