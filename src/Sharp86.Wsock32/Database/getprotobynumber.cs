using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Looks up a protocol by number. Stub: returns NULL. Forwards to ws2_32!getprotobynumber, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(54)]
public static class getprotobynumber
{
    public static uint Call(int number) => Sharp86.Ws2_32.getprotobynumber.Call(number);
}
