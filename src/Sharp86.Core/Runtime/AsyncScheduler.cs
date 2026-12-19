using Sharp86.Cpu;

namespace Sharp86.Runtime;

/// <summary>
/// Source of asynchronous events that call back into the guest (multimedia timers, finished
/// audio buffers, …). On Windows these callbacks run on other threads; Sharp86 runs them on its
/// single CPU between instructions or API calls.
/// </summary>
public interface IAsyncSource
{
    /// <summary>Gets a value indicating whether <see cref="Poll"/> has something to do right now (a cheap check).</summary>
    bool HasDueWork { get; }

    /// <summary>Runs all due callbacks (may call <see cref="Emulator.CallGuest"/>).</summary>
    void Poll();
}

/// <summary>
/// Delivers asynchronous guest callbacks. It is serviced every 4096 instructions, before each API
/// call and while the guest sleeps or waits. The interrupted guest context (registers, flags,
/// last error) is saved and restored around the callbacks, like a thread switch.
/// </summary>
/// <param name="emu">The emulator.</param>
public sealed class AsyncScheduler(Emulator emu)
{
    private readonly List<IAsyncSource> sources = [];
    private bool inService;

    /// <summary>Gets a value indicating whether at least one source is registered.</summary>
    public bool Active => this.sources.Count > 0;

    /// <summary>Adds a source; nothing happens if it is already registered.</summary>
    /// <param name="source">Source to add.</param>
    public void Register(IAsyncSource source)
    {
        if (!this.sources.Contains(source))
        {
            this.sources.Add(source);
        }
    }

    /// <summary>Removes a source.</summary>
    /// <param name="source">Source to remove.</param>
    public void Unregister(IAsyncSource source) => this.sources.Remove(source);

    /// <summary>Runs all due callbacks, unless this is already happening.</summary>
    public void Service()
    {
        if (this.inService || this.sources.Count == 0)
        {
            return;
        }

        IAsyncSource? due = null;
        foreach (var s in this.sources)
        {
            if (s.HasDueWork)
            {
                due = s;
                break;
            }
        }

        if (due == null)
        {
            return;
        }

        var cpu = emu.Cpu;
        var regs = (uint[])cpu.R.Clone();
        uint eip = cpu.Eip, flags = cpu.Eflags, lastError = emu.LastError;
        this.inService = true;
        try
        {
            foreach (var s in this.sources.ToArray())
            {
                if (s.HasDueWork)
                {
                    s.Poll();
                }
            }
        }
        finally
        {
            this.inService = false;
            Array.Copy(regs, cpu.R, 8);
            cpu.Eip = eip;
            cpu.Eflags = flags;
            emu.LastError = lastError;
        }
    }

    /// <summary>Sleeps for the given time while still delivering asynchronous callbacks.</summary>
    /// <param name="ms">Time in milliseconds (uint.MaxValue = infinite).</param>
    public void Sleep(uint ms)
    {
        emu.Console.Flush();
        if (!this.Active)
        {
            if (ms > 0 && ms != uint.MaxValue)
            {
                Thread.Sleep((int)Math.Min(ms, int.MaxValue));
            }

            return;
        }

        this.WaitUntil(() => false, ms);
    }

    /// <summary>
    /// Waits until <paramref name="condition"/> becomes true or the timeout (ms, uint.MaxValue = infinite) expires,
    /// delivering asynchronous callbacks meanwhile.
    /// </summary>
    /// <param name="condition">Checked again after every delivery of callbacks.</param>
    /// <param name="ms">Timeout in milliseconds.</param>
    /// <returns>The final value of the condition; false = timeout.</returns>
    public bool WaitUntil(Func<bool> condition, uint ms)
    {
        long deadline = ms == uint.MaxValue ? long.MaxValue : Environment.TickCount64 + ms;
        while (true)
        {
            this.Service();
            if (condition())
            {
                return true;
            }

            long left = deadline - Environment.TickCount64;
            if (left <= 0)
            {
                return false;
            }

            Thread.Sleep((int)Math.Min(left, 1));
        }
    }
}
