using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Starts a one-shot or periodic multimedia timer. The callback (or event) is delivered by the emulator's async scheduler.</summary>
[Dll("winmm.dll")]
public static class timeSetEvent
{
    public static uint Call(uint delay, uint resolution, uint callback, uint user, uint flags)
    {
        if (delay < 1 || delay > 1000000 || callback == 0) return 0;
        var t = new MmTimer { Id = Timers.NextId++, Delay = delay, Callback = callback, User = user, Flags = flags, NextDue = TimerQueue.Now + delay };
        Timers.Timers[t.Id] = t;
        E.Async.Register(Timers);
        Trace($"timeSetEvent: timer {t.Id}, {delay} ms, {(t.Periodic ? "periodic" : "one-shot")}");
        return t.Id;
    }
}
