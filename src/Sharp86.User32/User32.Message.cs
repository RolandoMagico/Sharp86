using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: sending and dispatching messages.</content>
public static partial class User32
{
    /// <summary>Calls a window procedure; built-in procedures run directly in .NET.</summary>
    public static uint CallProc(uint proc, Window? w, uint hwnd, uint msg, uint wp, uint lp, bool callerWide)
    {
        var ui = Ui;
        if (proc == ui.DefProcA || proc == ui.DefProcW)
        {
            return DefWindowProcCore(hwnd, msg, wp, lp, callerWide);
        }

        if (proc == ui.ControlProc)
        {
            return ControlProcCore(hwnd, msg, wp, lp, callerWide);
        }

        if (proc == ui.DefDlgA || proc == ui.DefDlgW)
        {
            return DefDlgProcCore(hwnd, msg, wp, lp, callerWide);
        }

        if (proc == 0)
        {
            return 0;
        }

        return E.CallGuest(proc, hwnd, msg, wp, lp);
    }

    /// <summary>SendMessage: calls the window procedure directly, converting text between ANSI and UTF-16 if needed.</summary>
    public static uint Send(Window w, uint msg, uint wp, uint lp, bool? callerWide = null)
    {
        if (w.Destroyed)
        {
            return 0;
        }

        if (!HasHooks(WH_CALLWNDPROC) && !HasHooks(WH_CALLWNDPROCRET))
        {
            return SendCore(w, msg, wp, lp, callerWide);
        }

        if (HasHooks(WH_CALLWNDPROC))
        {
            uint cwp = E.ProcessHeap.Alloc(16); // CWPSTRUCT: lParam, wParam, message, hwnd
            M.Write32(cwp, lp);
            M.Write32(cwp + 4, wp);
            M.Write32(cwp + 8, msg);
            M.Write32(cwp + 12, w.Handle);
            CallHooks(WH_CALLWNDPROC, 0, 1, cwp);
            E.ProcessHeap.Free(cwp);
            if (w.Destroyed)
            {
                return 0;
            }
        }

        uint result = SendCore(w, msg, wp, lp, callerWide);
        if (HasHooks(WH_CALLWNDPROCRET))
        {
            uint ret = E.ProcessHeap.Alloc(20); // CWPRETSTRUCT: lResult, lParam, wParam, message, hwnd
            M.Write32(ret, result);
            M.Write32(ret + 4, lp);
            M.Write32(ret + 8, wp);
            M.Write32(ret + 12, msg);
            M.Write32(ret + 16, w.Handle);
            CallHooks(WH_CALLWNDPROCRET, 0, 1, ret);
            E.ProcessHeap.Free(ret);
        }

        return result;
    }

    public static uint SendTo(uint hwnd, uint msg, uint wp, uint lp, bool callerWide)
    {
        if (hwnd == HWND_BROADCAST)
        {
            foreach (var t in Ui.TopLevel.ToArray())
            {
                Send(t, msg, wp, lp, callerWide);
            }

            return 1;
        }

        var w = Win(hwnd);
        return w == null ? Fail(ERROR_INVALID_WINDOW_HANDLE) : Send(w, msg, wp, lp, callerWide);
    }

    public static uint AllocText(string s, bool wide)
    {
        if (wide)
        {
            return E.AllocUtf16(s);
        }

        uint p = E.ProcessHeap.Alloc((uint)s.Length + 1);
        E.WriteAnsiString(p, s);
        return p;
    }

    /// <summary>Copies text into a buffer of <paramref name="size"/> characters (truncated, terminated); returns the length.</summary>
    public static int WriteText(uint buf, string s, uint size, bool wide)
    {
        if (buf == 0 || size == 0)
        {
            return 0;
        }

        if (s.Length > size - 1)
        {
            s = s[..(int)(size - 1)];
        }

        if (wide)
        {
            M.WriteUtf16(buf, s);
        }
        else
        {
            E.WriteAnsiString(buf, s);
        }

        return s.Length;
    }

    public static string ReadText(uint p, bool wide) => p == 0 ? string.Empty : wide ? U(p) : A(p);

    // ------------------------------------------------------------------ exported functions

    /// <summary>Calls a window procedure (used when subclassing).</summary>
    [Export]
    public static uint CallWindowProcA(uint proc, uint hwnd, uint msg, uint wp, uint lp) => CallProc(proc, Win(hwnd), hwnd, msg, wp, lp, false);

    /// <summary>Calls a window procedure (used when subclassing).</summary>
    [Export]
    public static uint CallWindowProcW(uint proc, uint hwnd, uint msg, uint wp, uint lp) => CallProc(proc, Win(hwnd), hwnd, msg, wp, lp, true);

    /// <summary>Calls the window procedure (or TIMERPROC) for a message.</summary>
    [Export]
    public static uint DispatchMessageA(uint pMsg) => DispatchCore(ReadMsg(pMsg), false);

    /// <summary>Calls the window procedure (or TIMERPROC) for a message.</summary>
    [Export]
    public static uint DispatchMessageW(uint pMsg) => DispatchCore(ReadMsg(pMsg), true);

    /// <summary>Checks whether the current message came from another thread.</summary>
    [Export]
    public static bool InSendMessage() => false;

    /// <summary>Returns how the current message was sent (ISMEX_NOSEND).</summary>
    [Export]
    public static uint InSendMessageEx(uint reserved) => 0;

    /// <summary>Returns a unique message number for a name.</summary>
    [Export]
    public static uint RegisterWindowMessageA(uint name)
    {
        string n = ReadText(name, false);
        var ui = Ui;
        if (!ui.RegisteredMessages.TryGetValue(n, out uint id))
        {
            ui.RegisteredMessages[n] = id = ui.NextMessage++;
        }

        return id;
    }

    /// <summary>Returns a unique message number for a name.</summary>
    [Export]
    public static uint RegisterWindowMessageW(uint name)
    {
        string n = ReadText(name, true);
        var ui = Ui;
        if (!ui.RegisteredMessages.TryGetValue(n, out uint id))
        {
            ui.RegisteredMessages[n] = id = ui.NextMessage++;
        }

        return id;
    }

    /// <summary>Replies to a message sent from another thread.</summary>
    [Export]
    public static bool ReplyMessage(uint result) => false;

    /// <summary>Calls a window procedure directly and returns its result.</summary>
    [Export]
    public static uint SendMessageA(uint hwnd, uint msg, uint wp, uint lp) => SendTo(hwnd, msg, wp, lp, false);

    /// <summary>Sends a message (there is no other thread that could time out).</summary>
    [Export]
    public static uint SendMessageTimeoutA(uint hwnd, uint msg, uint wp, uint lp, uint flags, uint timeout, uint pResult)
    {
        uint r = SendTo(hwnd, msg, wp, lp, false);
        if (pResult != 0)
        {
            M.Write32(pResult, r);
        }

        return 1;
    }

    /// <summary>Sends a message (there is no other thread that could time out).</summary>
    [Export]
    public static uint SendMessageTimeoutW(uint hwnd, uint msg, uint wp, uint lp, uint flags, uint timeout, uint pResult)
    {
        uint r = SendTo(hwnd, msg, wp, lp, true);
        if (pResult != 0)
        {
            M.Write32(pResult, r);
        }

        return 1;
    }

    /// <summary>Calls a window procedure directly and returns its result.</summary>
    [Export]
    public static uint SendMessageW(uint hwnd, uint msg, uint wp, uint lp) => SendTo(hwnd, msg, wp, lp, true);

    /// <summary>Sends a message without waiting for the result.</summary>
    [Export]
    public static bool SendNotifyMessageA(uint hwnd, uint msg, uint wp, uint lp)
    {
        SendTo(hwnd, msg, wp, lp, false);
        return true;
    }

    /// <summary>Sends a message without waiting for the result.</summary>
    [Export]
    public static bool SendNotifyMessageW(uint hwnd, uint msg, uint wp, uint lp)
    {
        SendTo(hwnd, msg, wp, lp, true);
        return true;
    }

    /// <summary>Sets extra information for the queue.</summary>
    [Export]
    public static uint SetMessageExtraInfo(uint value) => 0;

    /// <summary>Translates key messages into WM_CHAR (there is no keyboard input headless).</summary>
    [Export]
    public static bool TranslateMessage(uint pMsg) => false;

    // ------------------------------------------------------------------ private helpers

    private static uint SendCore(Window w, uint msg, uint wp, uint lp, bool? callerWide)
    {
        bool cw = callerWide ?? w.Wide;
        var ui = Ui;
        uint proc = w.WndProc;
        bool builtin = proc == ui.DefProcA || proc == ui.DefProcW || proc == ui.ControlProc || proc == ui.DefDlgA || proc == ui.DefDlgW;
        if (builtin || cw == w.Wide)
        {
            return CallProc(proc, w, w.Handle, msg, wp, lp, builtin ? cw : w.Wide);
        }

        switch (msg)
        {
            case WM_SETTEXT when lp != 0:
                {
                    string s = cw ? U(lp) : A(lp);
                    uint tmp = AllocText(s, w.Wide);
                    try
                    {
                        return CallProc(proc, w, w.Handle, msg, wp, tmp, w.Wide);
                    }
                    finally
                    {
                        E.ProcessHeap.Free(tmp);
                    }
                }

            case WM_GETTEXT when lp != 0 && wp > 0:
                {
                    uint tmp = E.ProcessHeap.Alloc((wp * 2) + 2, true);
                    try
                    {
                        uint n = CallProc(proc, w, w.Handle, msg, wp, tmp, w.Wide);
                        string s = w.Wide ? M.ReadUtf16(tmp, (int)n) : A(tmp);
                        return (uint)WriteText(lp, s, wp, cw);
                    }
                    finally
                    {
                        E.ProcessHeap.Free(tmp);
                    }
                }

            default:
                return CallProc(proc, w, w.Handle, msg, wp, lp, w.Wide);
        }
    }
}
