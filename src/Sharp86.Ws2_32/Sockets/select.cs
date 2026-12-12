using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Waits for socket readiness. Stub: no socket ever becomes ready, returns 0 after the timeout.</summary>
[Dll("ws2_32.dll"), Ordinal(18)]
public static class select
{
    public static int Call(int nfds, uint readFds, uint writeFds, uint exceptFds, uint timeout)
    {
        // No sockets can ever become ready: clear the sets and wait for the timeout.
        foreach (var set in new[] { readFds, writeFds, exceptFds }) if (set != 0) M.Write32(set, 0);
        if (timeout != 0) { long ms = M.Read32(timeout) * 1000L + M.Read32(timeout + 4) / 1000; E.Console.Flush(); Thread.Sleep((int)Math.Min(ms, int.MaxValue)); }
        return 0;
    }
}
