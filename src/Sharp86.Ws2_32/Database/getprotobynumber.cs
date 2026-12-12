using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Looks up a protocol by number (built-in table).</summary>
[Dll("ws2_32.dll"), Ordinal(54)]
public static class getprotobynumber
{
    public static uint Call(int number)
    {
        foreach (var (pn, num) in Protocols) if (num == number) return ProtoEnt(pn, num);
        return FailNull(WSANO_DATA);
    }
}
