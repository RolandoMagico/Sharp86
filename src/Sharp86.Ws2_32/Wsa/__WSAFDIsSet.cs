using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Helper behind the FD_ISSET macro.</summary>
[Dll("ws2_32.dll"), Ordinal(151)]
public static class __WSAFDIsSet
{
    public static int Call(uint s, uint set)
    {
        // fd_set: u_int fd_count; SOCKET fd_array[]
        uint count = M.Read32(set);
        for (uint i = 0; i < Math.Min(count, 1024u); i++) if (M.Read32(set + 4 + i * 4) == s) return 1;
        return 0;
    }
}
