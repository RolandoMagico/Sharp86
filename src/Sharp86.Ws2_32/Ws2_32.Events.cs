using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>ws2_32.dll: WSA events.</summary>
public static partial class Ws2_32
{
    public static bool IsSignaled(uint h) => E.Handles.Get(h) is Sharp86.Runtime.EventObject { Signaled: true };

    // ------------------------------------------------------------------ exported functions

    /// <summary>Closes an event object.</summary>
    [Export]
    public static bool WSACloseEvent(uint ev) => E.Handles.Close(ev) || FailB(WSA_INVALID_HANDLE);

    /// <summary>Creates a manual-reset event object (real).</summary>
    [Export]
    public static uint WSACreateEvent() => E.Handles.Add(new EventObject { ManualReset = true });

    /// <summary>Resets an event object.</summary>
    [Export]
    public static bool WSAResetEvent(uint ev)
    {
        if (E.Handles.Get(ev) is not EventObject e)
        {
            return FailB(WSA_INVALID_HANDLE);
        }

        e.Signaled = false;
        return true;
    }

    /// <summary>Signals an event object.</summary>
    [Export]
    public static bool WSASetEvent(uint ev)
    {
        if (E.Handles.Get(ev) is not EventObject e)
        {
            return FailB(WSA_INVALID_HANDLE);
        }

        e.Signaled = true;
        return true;
    }

    /// <summary>Waits for one or all event objects (manual-reset events are not reset).</summary>
    [Export]
    public static uint WSAWaitForMultipleEvents(uint count, uint events, bool waitAll, uint timeout, bool alertable)
    {
        if (count == 0 || count > 64 || events == 0)
        {
            return Fail(WSAEINVAL) | WSA_WAIT_FAILED;
        }

        var hs = Enumerable.Range(0, (int)count).Select(i => M.Read32(events + ((uint)i * 4))).ToArray();
        if (hs.Any(h => E.Handles.Get(h) is not EventObject))
        {
            E.LastError = WSA_INVALID_HANDLE;
            return WSA_WAIT_FAILED;
        }

        int hit = -1;
        bool Check()
        {
            if (waitAll)
            {
                if (hs.All(IsSignaled))
                {
                    hit = 0;
                    return true;
                }

                return false;
            }

            for (int i = 0; i < hs.Length; i++)
            {
                if (IsSignaled(hs[i]))
                {
                    hit = i;
                    return true;
                }
            }

            return false;
        }

        if (Check())
        {
            return WSA_WAIT_EVENT_0 + (uint)hit;
        }

        if (timeout == WSA_INFINITE && !E.Async.Active)
        {
            E.Log("sharp86: WSAWaitForMultipleEvents(INFINITE) would wait forever (no socket can signal the events).");
            throw new ProcessExitException(-1);
        }

        return E.Async.WaitUntil(Check, timeout) ? WSA_WAIT_EVENT_0 + (uint)hit : WSA_WAIT_TIMEOUT;
    }
}
