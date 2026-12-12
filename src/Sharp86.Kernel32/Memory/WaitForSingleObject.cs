using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WaitForSingleObject
{
    public static uint Call(uint h, uint ms)
    {
        if (TryAcquire(h))
            return WAIT_OBJECT_0;
        if (E.Handles.Get(h) == null)
            return Fail(ERROR_INVALID_HANDLE) | WAIT_FAILED;
        // Asynchronous callbacks (timers, audio) may signal the object while we wait
        if (E.Async.Active)
            return E.Async.WaitUntil(() => TryAcquire(h), ms) ? WAIT_OBJECT_0 : WAIT_TIMEOUT;
        if (ms == INFINITE)
        {
            E.Log($"sharp86: WaitForSingleObject(0x{h:X}, INFINITE) would wait forever (deadlock in the single-threaded emulator).");
            throw new ProcessExitException(-1);
        }

        Sleep.Call(ms);
        return WAIT_TIMEOUT;
    }
}
