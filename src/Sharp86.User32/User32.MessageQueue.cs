using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: the message queue, waiting and timers.</content>
public static partial class User32
{
    public static void Post(uint hwnd, uint msg, uint wp, uint lp)
    {
        var ui = Ui;
        ui.Posted.AddLast(new Msg(hwnd, msg, wp, lp, E.TickCount, ui.CursorX, ui.CursorY));
    }

    public static void WriteMsg(uint p, Msg m)
    {
        if (p == 0)
        {
            return;
        }

        uint[] f = [m.Hwnd, m.Message, m.WParam, m.LParam, m.Time, (uint)m.X, (uint)m.Y];
        for (int i = 0; i < f.Length; i++)
        {
            M.Write32(p + ((uint)i * 4), f[i]);
        }
    }

    public static Msg ReadMsg(uint p) => new(
        M.Read32(p),
        M.Read32(p + 4),
        M.Read32(p + 8),
        M.Read32(p + 12),
        M.Read32(p + 16),
        (int)M.Read32(p + 20),
        (int)M.Read32(p + 24));

    /// <summary>
    /// Takes the next message in Windows priority order: posted messages, WM_QUIT, WM_PAINT, WM_TIMER.
    /// </summary>
    public static bool TryGetMessage(uint hwnd, uint min, uint max, bool remove, out Msg m)
    {
        var ui = Ui;
        PumpInput();
        PumpDisplay();
        CheckCloseAfter();
        bool InRange(uint msg) => (min == 0 && max == 0) || (msg >= min && msg <= max);
        bool HwndOk(uint h) => hwnd == 0 || (hwnd == 0xFFFFFFFF ? h == 0 : h == hwnd || (Win(h) is { } c && IsDescendant(c, hwnd)));

        for (var n = ui.Posted.First; n != null; n = n.Next)
        {
            if (HwndOk(n.Value.Hwnd) && InRange(n.Value.Message))
            {
                m = n.Value;
                if (remove)
                {
                    ui.Posted.Remove(n);
                    if (m.Message is >= 0x100 and <= 0x2FF)
                    {
                        Trace($"input message 0x{m.Message:X} taken for 0x{m.Hwnd:X} (lParam 0x{m.LParam:X})");
                    }
                }

                ui.Last = m;
                return true;
            }
        }

        if (ui.QuitPosted)
        {
            m = new Msg(0, WM_QUIT, ui.QuitCode, 0, E.TickCount, ui.CursorX, ui.CursorY);
            if (remove)
            {
                ui.QuitPosted = false;
            }

            ui.Last = m;
            return true;
        }

        if (InRange(WM_PAINT))
        {
            foreach (var w in AllWindows())
            {
                if (w.NeedsPaint && ReallyVisible(w) && HwndOk(w.Handle))
                {
                    m = new Msg(w.Handle, WM_PAINT, 0, 0, E.TickCount, ui.CursorX, ui.CursorY);
                    ui.Last = m;
                    return true;
                }
            }
        }

        if (InRange(WM_TIMER))
        {
            long now = Environment.TickCount64;
            foreach (var t in ui.Timers.OrderBy(t => t.Due))
            {
                if (t.Due <= now && HwndOk(t.Hwnd))
                {
                    m = new Msg(t.Hwnd, WM_TIMER, t.Id, t.Proc, E.TickCount, ui.CursorX, ui.CursorY);
                    if (remove)
                    {
                        t.Due = now + Math.Max(10, t.Interval);
                    }

                    ui.Last = m;
                    return true;
                }
            }
        }

        m = default;
        return false;
    }

    public static bool IsDescendant(Window w, uint ancestor)
    {
        for (var p = w; p.IsChildWindow; p = p.Parent!)
        {
            if (p.Parent!.Handle == ancestor)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>GetMessage: waits for a message. In a headless run nobody can close the windows, so when the
    /// program waits with nothing left that could produce a message, Sharp86 closes its main window (WM_CLOSE).</summary>
    public static Msg WaitMessageCore(uint hwnd, uint min, uint max, bool remove = true, Func<bool>? idle = null)
    {
        var ui = Ui;
        while (true)
        {
            if (TryGetMessage(hwnd, min, max, remove, out var m))
            {
                return m;
            }

            E.Console.Flush();
            long now = Environment.TickCount64;
            if (InteractiveDisplay)
            {
                // a user can provide input: wait for it (and keep presenting frames), never close anything
                long due = ui.Timers.Count > 0 ? ui.Timers.Min(t => t.Due) : long.MaxValue;
                uint wait = (uint)Math.Clamp(due - now, 0, 16);
                E.Async.WaitUntil(() => ui.Posted.Count > 0 || ui.QuitPosted || E.Host.Display.HasInput, wait);
                continue;
            }

            long nextTimer = ui.Timers.Count > 0 ? ui.Timers.Min(t => t.Due) : long.MaxValue;
            long closeAt = CloseAfterDeadline();
            long next = Math.Min(nextTimer, closeAt);
            if (next != long.MaxValue)
            {
                E.Async.WaitUntil(() => ui.Posted.Count > 0 || ui.QuitPosted, (uint)Math.Clamp(next - now, 0, 1000));
                continue;
            }

            if (E.Async.Active && E.Async.WaitUntil(() => ui.Posted.Count > 0 || ui.QuitPosted, 1000))
            {
                continue;
            }

            if (!(idle ?? OnIdle)())
            {
                E.Log("sharp86: GetMessage would wait forever (no windows, timers or posted messages left) – ending the program.");
                throw new ProcessExitException(0);
            }
        }
    }

    public static bool OnIdle()
    {
        var ui = Ui;
        TakeScreenshot();
        var target = ui.TopLevel.FirstOrDefault(t => t.Visible && !ui.AutoClosed.Contains(t.Handle))
            ?? ui.TopLevel.FirstOrDefault(t => !ui.AutoClosed.Contains(t.Handle));
        if (target == null)
        {
            return false;
        }

        ui.AutoClosed.Add(target.Handle);
        E.Log($"sharp86: \"{target.Text}\" waits for user input, which a headless run cannot provide – closing the window (WM_CLOSE).");
        Post(target.Handle, WM_CLOSE, 0, 0);
        return true;
    }

    public static uint DispatchCore(Msg m, bool wide)
    {
        if (m.Message == WM_TIMER && m.LParam != 0)
        {
            return E.CallGuest(m.LParam, m.Hwnd, WM_TIMER, m.WParam, E.TickCount);
        }

        var w = Win(m.Hwnd);
        if (w == null)
        {
            return 0;
        }

        uint r = Send(w, m.Message, m.WParam, m.LParam, wide);
        return r;
    }

    public static uint SetTimerCore(uint hwnd, uint id, uint ms, uint proc)
    {
        var ui = Ui;
        if (hwnd != 0 && Win(hwnd) == null)
        {
            return Fail(ERROR_INVALID_WINDOW_HANDLE);
        }

        if (hwnd == 0)
        {
            var existing = id != 0 ? ui.Timers.FirstOrDefault(t => t.Hwnd == 0 && t.Id == id) : null;
            if (existing == null)
            {
                id = ui.NextTimerId++;
            }
        }

        ui.Timers.RemoveAll(t => t.Hwnd == hwnd && t.Id == id);
        ui.Timers.Add(new WinTimer { Hwnd = hwnd, Id = id, Proc = proc, Interval = Math.Max(10, ms), Due = Environment.TickCount64 + Math.Max(10, ms) });
        return hwnd == 0 ? id : (id == 0 ? 1 : id);
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Checks for pending mouse or keyboard input (none headless).</summary>
    [Export]
    public static bool GetInputState() => false;

    /// <summary>Waits for the next message. When nothing can produce one any more (no user input exists headless), the main window is closed with WM_CLOSE so that the program can end normally.</summary>
    [Export]
    public static int GetMessageA(uint pMsg, uint hwnd, uint min, uint max)
    {
        var m = WaitMessageCore(hwnd, min, max);
        WriteMsg(pMsg, m);
        GetMessageHook(pMsg, true);
        if (m.Message != WM_QUIT)
        {
            m = ReadMsg(pMsg);
        }

        return m.Message == WM_QUIT ? 0 : 1;
    }

    /// <summary>Returns extra information of the last input message.</summary>
    [Export]
    public static uint GetMessageExtraInfo() => 0;

    /// <summary>Returns the cursor position at the last message retrieved.</summary>
    [Export]
    public static uint GetMessagePos() => (uint)(Ui.Last.X & 0xFFFF) | ((uint)Ui.Last.Y << 16);

    /// <summary>Returns the time of the last message retrieved.</summary>
    [Export]
    public static uint GetMessageTime() => Ui.Last.Time;

    /// <summary>Waits for the next message. When nothing can produce one any more (no user input exists headless), the main window is closed with WM_CLOSE so that the program can end normally.</summary>
    [Export]
    public static int GetMessageW(uint pMsg, uint hwnd, uint min, uint max)
    {
        var m = WaitMessageCore(hwnd, min, max);
        WriteMsg(pMsg, m);
        GetMessageHook(pMsg, true);
        if (m.Message != WM_QUIT)
        {
            m = ReadMsg(pMsg);
        }

        return m.Message == WM_QUIT ? 0 : 1;
    }

    /// <summary>Returns which kinds of messages are waiting.</summary>
    [Export]
    public static uint GetQueueStatus(uint flags)
    {
        var ui = Ui;
        uint s = 0;
        if (ui.Posted.Count > 0 || ui.QuitPosted)
        {
            s |= 0x8;                                         // QS_POSTMESSAGE
        }

        if (ui.Timers.Any(t => t.Due <= Environment.TickCount64))
        {
            s |= 0x10;                       // QS_TIMER
        }

        if (AllWindows().Any(w => w.NeedsPaint && ReallyVisible(w)))
        {
            s |= 0x20;                    // QS_PAINT
        }

        s &= flags;
        return (s << 16) | s;
    }

    /// <summary>Stops a timer.</summary>
    [Export]
    public static bool KillTimer(uint hwnd, uint id) => Ui.Timers.RemoveAll(t => t.Hwnd == hwnd && t.Id == id) > 0;

    /// <summary>Waits for objects or for a message in the queue.</summary>
    [Export]
    public static uint MsgWaitForMultipleObjects(uint count, uint handles, bool waitAll, uint ms, uint wakeMask) => MsgWaitForMultipleObjectsEx(count, handles, ms, wakeMask, waitAll ? 1u : 0u);

    /// <summary>Waits for events or a message in the queue (WAIT_OBJECT_0 + count = message available).</summary>
    [Export]
    public static uint MsgWaitForMultipleObjectsEx(uint count, uint handles, uint ms, uint wakeMask, uint flags)
    {
        var ui = Ui;
        bool waitAll = (flags & 1) != 0;
        long deadline = ms == 0xFFFFFFFF ? long.MaxValue : Environment.TickCount64 + ms;
        var hs = Enumerable.Range(0, (int)count).Select(i => M.Read32(handles + ((uint)i * 4))).ToArray();
        while (true)
        {
            var signaled = hs.Select(h => E.Handles.Get(h) is EventObject { Signaled: true } || E.Handles.Get(h) is ThreadObject { Finished: true }).ToArray();
            if (waitAll ? count > 0 && signaled.All(s => s) : signaled.Any(s => s))
            {
                int i = Array.IndexOf(signaled, true);
                foreach (var h in waitAll ? hs : [hs[i]])
                {
                    if (E.Handles.Get(h) is EventObject { ManualReset: false } e)
                    {
                        e.Signaled = false;
                    }
                }

                return (uint)(waitAll ? 0 : i);
            }

            if (TryGetMessage(0, 0, 0, false, out _))
            {
                return count;
            }

            long now = Environment.TickCount64;
            if (now >= deadline)
            {
                return 258; // WAIT_TIMEOUT
            }

            E.Console.Flush();
            bool canWake = ui.Timers.Count > 0 || E.Async.Active || deadline != long.MaxValue || InteractiveDisplay;
            if (!canWake && !OnIdle())
            {
                return 0xFFFFFFFF;
            }

            E.Async.WaitUntil(() => ui.Posted.Count > 0 || ui.QuitPosted || E.Host.Display.HasInput, (uint)Math.Clamp(Math.Min(deadline, now + 10) - now, 1, 10));
        }
    }

    /// <summary>Returns the next message without waiting (PM_REMOVE takes it out of the queue).</summary>
    [Export]
    public static bool PeekMessageA(uint pMsg, uint hwnd, uint min, uint max, uint flags)
    {
        E.Async.Service();
        if (!TryGetMessage(hwnd, min, max, (flags & PM_REMOVE) != 0, out var m))
        {
            return false;
        }

        WriteMsg(pMsg, m);
        GetMessageHook(pMsg, (flags & PM_REMOVE) != 0);
        return true;
    }

    /// <summary>Returns the next message without waiting (PM_REMOVE takes it out of the queue).</summary>
    [Export]
    public static bool PeekMessageW(uint pMsg, uint hwnd, uint min, uint max, uint flags)
    {
        E.Async.Service();
        if (!TryGetMessage(hwnd, min, max, (flags & PM_REMOVE) != 0, out var m))
        {
            return false;
        }

        WriteMsg(pMsg, m);
        GetMessageHook(pMsg, (flags & PM_REMOVE) != 0);
        return true;
    }

    /// <summary>Puts a message into the queue.</summary>
    [Export]
    public static bool PostMessageA(uint hwnd, uint msg, uint wp, uint lp)
    {
        if (hwnd == HWND_BROADCAST)
        {
            foreach (var t in Ui.TopLevel)
            {
                Post(t.Handle, msg, wp, lp);
            }

            return true;
        }

        if (hwnd != 0 && Win(hwnd) == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        Post(hwnd, msg, wp, lp);
        return true;
    }

    /// <summary>Puts a message into the queue.</summary>
    [Export]
    public static bool PostMessageW(uint hwnd, uint msg, uint wp, uint lp)
    {
        if (hwnd == HWND_BROADCAST)
        {
            foreach (var t in Ui.TopLevel)
            {
                Post(t.Handle, msg, wp, lp);
            }

            return true;
        }

        if (hwnd != 0 && Win(hwnd) == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        Post(hwnd, msg, wp, lp);
        return true;
    }

    /// <summary>Makes the next GetMessage return WM_QUIT (FALSE).</summary>
    [Export]
    public static void PostQuitMessage(int code)
    {
        Ui.QuitPosted = true;
        Ui.QuitCode = (uint)code;
    }

    /// <summary>Puts a message without a window into the queue (there is only one thread).</summary>
    [Export]
    public static bool PostThreadMessageA(uint threadId, uint msg, uint wp, uint lp)
    {
        Post(0, msg, wp, lp);
        return true;
    }

    /// <summary>Puts a message without a window into the queue (there is only one thread).</summary>
    [Export]
    public static bool PostThreadMessageW(uint threadId, uint msg, uint wp, uint lp)
    {
        Post(0, msg, wp, lp);
        return true;
    }

    /// <summary>Starts a timer (tolerance is ignored).</summary>
    [Export]
    public static uint SetCoalescableTimer(uint hwnd, uint id, uint ms, uint proc, uint tolerance) => SetTimerCore(hwnd, id, ms, proc);

    /// <summary>Starts a timer that posts WM_TIMER (or calls a TIMERPROC from DispatchMessage).</summary>
    [Export]
    public static uint SetTimer(uint hwnd, uint id, uint ms, uint proc) => SetTimerCore(hwnd, id, ms, proc);

    /// <summary>Waits until a message is available.</summary>
    [Export]
    public static bool WaitMessage()
    {
        WaitMessageCore(0, 0, 0, remove: false);
        return true;
    }

    // ------------------------------------------------------------------ private helpers

    private static long CloseAfterDeadline()
    {
        var ui = Ui;
        uint ms = E.Options.CloseAfterMs;
        if (ms == 0 || ui.CloseAfterDone || ui.FirstWindowTicks < 0)
        {
            return long.MaxValue;
        }

        return ui.FirstWindowTicks + ms;
    }

    private static void CheckCloseAfter()
    {
        var ui = Ui;
        if (ui.CloseAfterDone)
        {
            // programs with their own game loop may ignore WM_CLOSE: end them after a grace period
            if (Environment.TickCount64 - ui.CloseAfterAt > 5000)
            {
                E.Log("sharp86: the program did not end within 5 s after WM_CLOSE – terminating it.");
                throw new ProcessExitException(0);
            }

            return;
        }

        if (CloseAfterDeadline() > Environment.TickCount64)
        {
            return;
        }

        ui.CloseAfterDone = true;
        ui.CloseAfterAt = Environment.TickCount64;
        TakeScreenshot();
        var main = ui.TopLevel.FirstOrDefault(t => t.Owner == 0 && t.Visible) ?? ui.TopLevel.FirstOrDefault();
        if (main == null)
        {
            return;
        }

        E.Log($"sharp86: --close-after reached – closing \"{main.Text}\" (WM_CLOSE).");
        ui.AutoClosed.Add(main.Handle);
        Post(main.Handle, WM_CLOSE, 0, 0);
    }
}
