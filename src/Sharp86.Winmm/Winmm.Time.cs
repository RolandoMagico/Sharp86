using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>winmm.dll: multimedia timers.</summary>
public static partial class Winmm
{
    public sealed class MmTimer
    {
        public uint Id;
        public uint Delay;
        public uint Callback;
        public uint User;
        public uint Flags;
        public long NextDue;

        public bool Periodic => (this.Flags & 1) != 0;
    }

    /// <summary>All active timeSetEvent timers; delivered by the emulator's async scheduler.</summary>
    public sealed class TimerQueue : IAsyncSource
    {
        public readonly Dictionary<uint, MmTimer> Timers = new();
        public uint NextId = 1;

        public static long Now => Environment.TickCount64;

        public bool HasDueWork
        {
            get
            {
                long now = Now;
                foreach (var t in this.Timers.Values)
                {
                    if (t.NextDue <= now)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public void Poll()
        {
            long now = Now;
            foreach (var t in this.Timers.Values.Where(t => t.NextDue <= now).ToList())
            {
                if (!this.Timers.ContainsKey(t.Id))
                {
                    continue;
                }

                if (t.Periodic)
                {
                    t.NextDue = Math.Max(t.NextDue + t.Delay, now - (t.Delay * 10L)); // catch up, but never burst endlessly
                }
                else
                {
                    this.Timers.Remove(t.Id);
                }

                const uint TIME_CALLBACK_EVENT_SET = 0x10, TIME_CALLBACK_EVENT_PULSE = 0x20;
                if ((t.Flags & (TIME_CALLBACK_EVENT_SET | TIME_CALLBACK_EVENT_PULSE)) != 0)
                {
                    if (E.Handles.Get(t.Callback) is EventObject ev)
                    {
                        ev.Signaled = true;
                    }
                }
                else
                {
                    E.CallGuest(t.Callback, t.Id, 0, t.User, 0, 0);
                }
            }

            if (this.Timers.Count == 0)
            {
                E.Async.Unregister(this);
            }
        }
    }

    public static readonly TimerQueue Timers = new();

    // ------------------------------------------------------------------ exported functions

    /// <summary>Requests a minimum timer resolution. The emulator always uses 1 ms, so this only validates the argument.</summary>
    [Export]
    public static uint timeBeginPeriod(uint period) => period == 0 ? TIMERR_NOCANDO : MMSYSERR_NOERROR;

    /// <summary>Ends a timeBeginPeriod request.</summary>
    [Export]
    public static uint timeEndPeriod(uint period) => period == 0 ? TIMERR_NOCANDO : MMSYSERR_NOERROR;

    /// <summary>Returns the timer resolution range (1 ms … 1000 s).</summary>
    [Export]
    public static uint timeGetDevCaps(uint ptc, uint size)
    {
        if (size < 8)
        {
            return TIMERR_NOCANDO;
        }

        M.Write32(ptc, 1);          // wPeriodMin
        M.Write32(ptc + 4, 1000000); // wPeriodMax
        return MMSYSERR_NOERROR;
    }

    /// <summary>Returns the system time as MMTIME (TIME_MS).</summary>
    [Export]
    public static uint timeGetSystemTime(uint pmmt, uint size)
    {
        if (size < 8)
        {
            return MMSYSERR_INVALPARAM;
        }

        M.Write32(pmmt, TIME_MS);
        M.Write32(pmmt + 4, E.TickCount);
        return MMSYSERR_NOERROR;
    }

    /// <summary>Returns the system time in milliseconds (same clock as GetTickCount, 1 ms resolution).</summary>
    [Export]
    public static uint timeGetTime() => E.TickCount;

    /// <summary>Cancels a multimedia timer.</summary>
    [Export]
    public static uint timeKillEvent(uint id) => Timers.Timers.Remove(id) ? MMSYSERR_NOERROR : MMSYSERR_INVALPARAM;

    /// <summary>Starts a one-shot or periodic multimedia timer. The callback (or event) is delivered by the emulator's async scheduler.</summary>
    [Export]
    public static uint timeSetEvent(uint delay, uint resolution, uint callback, uint user, uint flags)
    {
        if (delay < 1 || delay > 1000000 || callback == 0)
        {
            return 0;
        }

        var t = new MmTimer { Id = Timers.NextId++, Delay = delay, Callback = callback, User = user, Flags = flags, NextDue = TimerQueue.Now + delay };
        Timers.Timers[t.Id] = t;
        E.Async.Register(Timers);
        Trace($"timeSetEvent: timer {t.Id}, {delay} ms, {(t.Periodic ? "periodic" : "one-shot")}");
        return t.Id;
    }
}
