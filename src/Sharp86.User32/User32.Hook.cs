using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>
/// user32.dll: hooks (SetWindowsHookEx). Hooks are chained per type, newest first, and called where Windows
/// calls them: WH_CBT on window creation/destruction/activation/focus, WH_CALLWNDPROC(RET) around
/// SendMessage, WH_GETMESSAGE in GetMessage/PeekMessage, WH_MSGFILTER in dialog loops and CallMsgFilter.
/// Keyboard, mouse and journal hooks are accepted but never called (there is no input headless).
/// MFC relies on WH_CBT/HCBT_CREATEWND to subclass every window it creates.
/// </content>
public static partial class User32
{
    public const int WH_MSGFILTER = -1;
    public const int WH_JOURNALRECORD = 0;
    public const int WH_JOURNALPLAYBACK = 1;
    public const int WH_KEYBOARD = 2;
    public const int WH_GETMESSAGE = 3;
    public const int WH_CALLWNDPROC = 4;
    public const int WH_CBT = 5;
    public const int WH_SYSMSGFILTER = 6;
    public const int WH_MOUSE = 7;
    public const int WH_DEBUG = 9;
    public const int WH_SHELL = 10;
    public const int WH_FOREGROUNDIDLE = 11;
    public const int WH_CALLWNDPROCRET = 12;
    public const int WH_KEYBOARD_LL = 13;
    public const int WH_MOUSE_LL = 14;
    public const int HCBT_MOVESIZE = 0;
    public const int HCBT_MINMAX = 1;
    public const int HCBT_CREATEWND = 3;
    public const int HCBT_DESTROYWND = 4;
    public const int HCBT_ACTIVATE = 5;
    public const int HCBT_SETFOCUS = 9;
    public const int MSGF_DIALOGBOX = 0;

    public sealed class HookObject
    {
        public uint Handle;
        public uint Proc;
        public uint Module;
        public uint Thread;
        public int Type;
        public bool Wide;
        public bool Removed;
    }

    private static Dictionary<int, List<HookObject>> HookTable
    {
        get
        {
            if (!E.State.TryGetValue("user32.hooks", out var h))
            {
                E.State["user32.hooks"] = h = new Dictionary<int, List<HookObject>>();
            }

            return (Dictionary<int, List<HookObject>>)h;
        }
    }

    public static IReadOnlyList<HookObject> HookObjects(int type) => HookTable.TryGetValue(type, out var l) ? l : [];

    public static bool HasHooks(int type) => HookTable.TryGetValue(type, out var l) && l.Count > 0;

    public static uint SetHook(int type, uint proc, uint module, uint thread, bool wide)
    {
        if (type < WH_MSGFILTER || type > WH_MOUSE_LL || proc == 0)
        {
            return Fail(1426); // ERROR_INVALID_HOOK_FILTER
        }

        var h = new HookObject { Type = type, Proc = proc, Module = module, Thread = thread, Wide = wide };
        h.Handle = E.Handles.Add(h);
        var table = HookTable;
        if (!table.TryGetValue(type, out var list))
        {
            table[type] = list = [];
        }

        list.Insert(0, h);
        Trace($"SetWindowsHookEx(type={type}, proc=0x{proc:X8}) -> 0x{h.Handle:X}");
        return h.Handle;
    }

    public static bool Unhook(uint hhook)
    {
        if (E.Handles.Get(hhook) is not HookObject h || h.Removed)
        {
            return FailB(1404); // ERROR_INVALID_HOOK_HANDLE
        }

        h.Removed = true;
        if (HookTable.TryGetValue(h.Type, out var list))
        {
            list.Remove(h);
        }

        E.Handles.Close(hhook);
        return true;
    }

    /// <summary>Calls the first hook of a type (it passes the call on with CallNextHookEx).</summary>
    public static uint CallHooks(int type, int code, uint wp, uint lp)
    {
        if (!HookTable.TryGetValue(type, out var list) || list.Count == 0)
        {
            return 0;
        }

        return E.CallGuest(list[0].Proc, (uint)code, wp, lp);
    }

    /// <summary>CallNextHookEx: calls the hook after <paramref name="hhook"/> in its chain.</summary>
    public static uint CallNextHook(uint hhook, int code, uint wp, uint lp)
    {
        if (E.Handles.Get(hhook) is not HookObject h)
        {
            return 0;
        }

        if (!HookTable.TryGetValue(h.Type, out var list))
        {
            return 0;
        }

        int i = list.IndexOf(h);
        if (i < 0 || i + 1 >= list.Count)
        {
            return 0;
        }

        return E.CallGuest(list[i + 1].Proc, (uint)code, wp, lp);
    }

    /// <summary>WH_CBT notification; a non-zero result vetoes the action.</summary>
    public static bool CbtVetoes(int code, uint wp, uint lp) => HasHooks(WH_CBT) && CallHooks(WH_CBT, code, wp, lp) != 0;

    /// <summary>WH_GETMESSAGE for a message that was just copied to the guest MSG at <paramref name="pMsg"/>.</summary>
    public static void GetMessageHook(uint pMsg, bool removed)
    {
        if (pMsg != 0 && HasHooks(WH_GETMESSAGE))
        {
            CallHooks(WH_GETMESSAGE, 0, removed ? 1u : 0u, pMsg);
        }
    }

    /// <summary>WH_SYSMSGFILTER and WH_MSGFILTER; true if a hook processed the message.</summary>
    public static bool MsgFilter(uint pMsg, int code)
    {
        if (HasHooks(WH_SYSMSGFILTER) && CallHooks(WH_SYSMSGFILTER, code, 0, pMsg) != 0)
        {
            return true;
        }

        return HasHooks(WH_MSGFILTER) && CallHooks(WH_MSGFILTER, code, 0, pMsg) != 0;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Passes a message to the WH_SYSMSGFILTER and WH_MSGFILTER hooks; TRUE if one processed it.</summary>
    [Export]
    public static bool CallMsgFilterA(uint pMsg, int code) => MsgFilter(pMsg, code);

    /// <summary>Passes a message to the WH_SYSMSGFILTER and WH_MSGFILTER hooks; TRUE if one processed it.</summary>
    [Export]
    public static bool CallMsgFilterW(uint pMsg, int code) => MsgFilter(pMsg, code);

    /// <summary>Passes a hook call on to the next hook in the chain.</summary>
    [Export]
    public static uint CallNextHookEx(uint hhook, int code, uint wp, uint lp) => CallNextHook(hhook, code, wp, lp);

    /// <summary>Passes a hook call on to the next hook (Windows 3.x API).</summary>
    [Export]
    public static uint DefHookProc(int code, uint wp, uint lp, uint phhook) => CallNextHook(phhook != 0 ? M.Read32(phhook) : 0, code, wp, lp);

    /// <summary>Installs a hook procedure (Windows 3.x API).</summary>
    [Export]
    public static uint SetWindowsHookA(int type, uint proc) => SetHook(type, proc, 0, E.ThreadId, false);

    /// <summary>Installs a hook procedure at the start of a hook chain (WH_CBT, WH_CALLWNDPROC, WH_GETMESSAGE, WH_MSGFILTER, …).</summary>
    [Export]
    public static uint SetWindowsHookExA(int type, uint proc, uint module, uint threadId) => SetHook(type, proc, module, threadId, false);

    /// <summary>Installs a hook procedure at the start of a hook chain (WH_CBT, WH_CALLWNDPROC, WH_GETMESSAGE, WH_MSGFILTER, …).</summary>
    [Export]
    public static uint SetWindowsHookExW(int type, uint proc, uint module, uint threadId) => SetHook(type, proc, module, threadId, true);

    /// <summary>Installs a hook procedure (Windows 3.x API).</summary>
    [Export]
    public static uint SetWindowsHookW(int type, uint proc) => SetHook(type, proc, 0, E.ThreadId, true);

    /// <summary>Removes a hook procedure (Windows 3.x API).</summary>
    [Export]
    public static bool UnhookWindowsHook(int type, uint proc)
    {
        if (HookObjects(type).FirstOrDefault(h => h.Proc == proc) is { } hook)
        {
            return Unhook(hook.Handle);
        }

        return false;
    }

    /// <summary>Removes a hook procedure.</summary>
    [Export]
    public static bool UnhookWindowsHookEx(uint hhook) => Unhook(hhook);
}
