using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Converts a binary IPv4/IPv6 address into its text form.</summary>
[Dll("ws2_32.dll")]
public static class inet_ntop
{
    public static uint Call(int family, uint src, uint buffer, uint size)
    {
        string? s = NtopCore(family, src);
        if (s == null) return 0;
        if (buffer == 0 || size < s.Length + 1) return FailNull(WSAEINVAL);
        E.WriteAnsiString(buffer, s);
        return buffer;
    }
}
