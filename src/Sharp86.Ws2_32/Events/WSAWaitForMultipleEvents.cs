using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Waits for one or all event objects (manual-reset events are not reset).</summary>
[Dll("ws2_32.dll")]
public static class WSAWaitForMultipleEvents
{
    public static uint Call(uint count, uint events, bool waitAll, uint timeout, bool alertable)
    {
        if (count == 0 || count > 64 || events == 0) return Fail(WSAEINVAL) | WSA_WAIT_FAILED;
        var hs = Enumerable.Range(0, (int)count).Select(i => M.Read32(events + (uint)i * 4)).ToArray();
        if (hs.Any(h => E.Handles.Get(h) is not EventObject)) { E.LastError = WSA_INVALID_HANDLE; return WSA_WAIT_FAILED; }
        int hit = -1;
        bool Check()
        {
            if (waitAll) { if (hs.All(IsSignaled)) { hit = 0; return true; } return false; }
            for (int i = 0; i < hs.Length; i++) if (IsSignaled(hs[i])) { hit = i; return true; }
            return false;
        }
        if (Check()) return WSA_WAIT_EVENT_0 + (uint)hit;
        if (timeout == WSA_INFINITE && !E.Async.Active)
        {
            E.Log("sharp86: WSAWaitForMultipleEvents(INFINITE) would wait forever (no socket can signal the events).");
            throw new ProcessExitException(-1);
        }
        return E.Async.WaitUntil(Check, timeout) ? WSA_WAIT_EVENT_0 + (uint)hit : WSA_WAIT_TIMEOUT;
    }
}
