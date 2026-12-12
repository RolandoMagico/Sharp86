using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WaitForMultipleObjects
{
    public static uint Call(uint n, uint handles, bool waitAll, uint ms)
    {
        var hs = Enumerable.Range(0, (int)n).Select(i => M.Read32(handles + (uint)i * 4)).ToArray();
        if (waitAll)
        {
            foreach (var h in hs)
                if (!TryAcquire(h))
                {
                    if (ms == 0)
                        return WAIT_TIMEOUT;
                    return WaitForSingleObject.Call(h, ms) == WAIT_TIMEOUT ? WAIT_TIMEOUT : WAIT_OBJECT_0;
                }

            return WAIT_OBJECT_0;
        }

        for (int i = 0; i < hs.Length; i++)
            if (TryAcquire(hs[i]))
                return WAIT_OBJECT_0 + (uint)i;
        if (E.Async.Active)
        {
            // Asynchronous callbacks (timers, audio) may signal one of the objects while we wait
            int hit = -1;
            E.Async.WaitUntil(() => { for (int i = 0; i < hs.Length; i++) if (TryAcquire(hs[i])) { hit = i; return true; } return false; }, ms);
            return hit >= 0 ? WAIT_OBJECT_0 + (uint)hit : WAIT_TIMEOUT;
        }
        if (ms == INFINITE)
        {
            E.Log("sharp86: WaitForMultipleObjects(INFINITE) – deadlock.");
            throw new ProcessExitException(-1);
        }

        Sleep.Call(ms);
        return WAIT_TIMEOUT;
    }
}
