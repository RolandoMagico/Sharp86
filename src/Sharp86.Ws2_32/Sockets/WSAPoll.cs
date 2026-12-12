using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Waits for socket events (poll). Stub: every valid descriptor reports POLLNVAL.</summary>
[Dll("ws2_32.dll")]
public static class WSAPoll
{
    public static int Call(uint fds, uint count, int timeout)
    {
        // WSAPOLLFD: SOCKET fd; SHORT events; SHORT revents. No socket is valid, so every entry reports POLLNVAL.
        const ushort POLLNVAL = 0x20;
        int n = 0;
        for (uint i = 0; i < count; i++)
        {
            uint fd = M.Read32(fds + i * 8);
            ushort revents = fd == INVALID_SOCKET ? (ushort)0 : POLLNVAL;
            M.Write16(fds + i * 8 + 6, revents);
            if (revents != 0) n++;
        }
        return n;
    }
}
