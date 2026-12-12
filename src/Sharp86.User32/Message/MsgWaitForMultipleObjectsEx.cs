using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Waits for events or a message in the queue (WAIT_OBJECT_0 + count = message available).</summary>
[Dll("user32.dll")]
public static class MsgWaitForMultipleObjectsEx
{
    public static uint Call(uint count, uint handles, uint ms, uint wakeMask, uint flags)
    {
        var ui = Ui;
        bool waitAll = (flags & 1) != 0;
        long deadline = ms == 0xFFFFFFFF ? long.MaxValue : Environment.TickCount64 + ms;
        var hs = Enumerable.Range(0, (int)count).Select(i => M.Read32(handles + (uint)i * 4)).ToArray();
        while (true)
        {
            var signaled = hs.Select(h => E.Handles.Get(h) is EventObject { Signaled: true } || E.Handles.Get(h) is ThreadObject { Finished: true }).ToArray();
            if (waitAll ? count > 0 && signaled.All(s => s) : signaled.Any(s => s))
            {
                int i = Array.IndexOf(signaled, true);
                foreach (var h in waitAll ? hs : [hs[i]]) if (E.Handles.Get(h) is EventObject { ManualReset: false } e) e.Signaled = false;
                return (uint)(waitAll ? 0 : i);
            }
            if (TryGetMessage(0, 0, 0, false, out _)) return count;
            long now = Environment.TickCount64;
            if (now >= deadline) return 258; // WAIT_TIMEOUT
            E.Console.Flush();
            bool canWake = ui.Timers.Count > 0 || E.Async.Active || deadline != long.MaxValue || InteractiveDisplay;
            if (!canWake && !OnIdle()) return 0xFFFFFFFF;
            E.Async.WaitUntil(() => ui.Posted.Count > 0 || ui.QuitPosted || E.Host.Display.HasInput, (uint)Math.Clamp(Math.Min(deadline, now + 10) - now, 1, 10));
        }
    }
}
