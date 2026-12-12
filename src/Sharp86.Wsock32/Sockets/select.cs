using Sharp86.Runtime;

namespace Sharp86.Wsock32;

/// <summary>Waits for socket readiness. Stub: no socket ever becomes ready, returns 0 after the timeout. Forwards to ws2_32!select, as on Windows.</summary>
[Dll("wsock32.dll"), Ordinal(18)]
public static class select
{
    public static int Call(int nfds, uint readFds, uint writeFds, uint exceptFds, uint timeout) => Sharp86.Ws2_32.select.Call(nfds, readFds, writeFds, exceptFds, timeout);
}
