using Sharp86.Runtime;
using static Sharp86.Api.W;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>
/// Headless window manager: window classes, windows, the message queue, timers and painting.
/// Windows are never shown on the Mac; each one draws into an off-screen bitmap (its client area),
/// so GDI output is real and can be saved with --screenshot.
/// </summary>
public static partial class User32Shared
{
    // ------------------------------------------------------------------ constants

    public const uint WM_NULL = 0x00, WM_CREATE = 0x01, WM_DESTROY = 0x02, WM_MOVE = 0x03, WM_SIZE = 0x05,
        WM_ACTIVATE = 0x06, WM_SETFOCUS = 0x07, WM_KILLFOCUS = 0x08, WM_ENABLE = 0x0A, WM_SETREDRAW = 0x0B,
        WM_SETTEXT = 0x0C, WM_GETTEXT = 0x0D, WM_GETTEXTLENGTH = 0x0E, WM_PAINT = 0x0F, WM_CLOSE = 0x10,
        WM_QUERYENDSESSION = 0x11, WM_QUIT = 0x12, WM_QUERYOPEN = 0x13, WM_ERASEBKGND = 0x14, WM_SHOWWINDOW = 0x18,
        WM_ACTIVATEAPP = 0x1C, WM_SETCURSOR = 0x20, WM_MOUSEACTIVATE = 0x21, WM_GETMINMAXINFO = 0x24,
        WM_SETFONT = 0x30, WM_GETFONT = 0x31, WM_WINDOWPOSCHANGING = 0x46, WM_WINDOWPOSCHANGED = 0x47,
        WM_NOTIFYFORMAT = 0x55, WM_GETICON = 0x7F, WM_SETICON = 0x80, WM_NCCREATE = 0x81, WM_NCDESTROY = 0x82,
        WM_NCCALCSIZE = 0x83, WM_NCHITTEST = 0x84, WM_NCPAINT = 0x85, WM_NCACTIVATE = 0x86, WM_GETDLGCODE = 0x87,
        WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_CHAR = 0x102, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105,
        WM_SYSCHAR = 0x106, WM_INITDIALOG = 0x110, WM_COMMAND = 0x111, WM_SYSCOMMAND = 0x112, WM_TIMER = 0x113,
        WM_HSCROLL = 0x114, WM_VSCROLL = 0x115, WM_INITMENU = 0x116, WM_CTLCOLORMSGBOX = 0x132,
        WM_CTLCOLOREDIT = 0x133, WM_CTLCOLORLISTBOX = 0x134, WM_CTLCOLORBTN = 0x135, WM_CTLCOLORDLG = 0x136,
        WM_CTLCOLORSCROLLBAR = 0x137, WM_CTLCOLORSTATIC = 0x138, WM_PARENTNOTIFY = 0x210, WM_USER = 0x400;

    public const uint WS_POPUP = 0x80000000, WS_CHILD = 0x40000000, WS_MINIMIZE = 0x20000000, WS_VISIBLE = 0x10000000,
        WS_DISABLED = 0x08000000, WS_CLIPSIBLINGS = 0x04000000, WS_CLIPCHILDREN = 0x02000000, WS_MAXIMIZE = 0x01000000,
        WS_CAPTION = 0x00C00000, WS_BORDER = 0x00800000, WS_DLGFRAME = 0x00400000, WS_VSCROLL = 0x00200000,
        WS_HSCROLL = 0x00100000, WS_SYSMENU = 0x00080000, WS_THICKFRAME = 0x00040000;
    public const uint WS_EX_DLGMODALFRAME = 0x1, WS_EX_NOPARENTNOTIFY = 0x4, WS_EX_TOPMOST = 0x8,
        WS_EX_CLIENTEDGE = 0x200, WS_EX_STATICEDGE = 0x20000;
    public const uint CS_OWNDC = 0x20, CS_CLASSDC = 0x40, CS_PARENTDC = 0x80;
    public const int CW_USEDEFAULT = unchecked((int)0x80000000);
    public const int GWL_WNDPROC = -4, GWL_HINSTANCE = -6, GWL_HWNDPARENT = -8, GWL_ID = -12, GWL_STYLE = -16,
        GWL_EXSTYLE = -20, GWL_USERDATA = -21;
    public const int SW_HIDE = 0, SW_SHOWNORMAL = 1, SW_SHOWMINIMIZED = 2, SW_MAXIMIZE = 3, SW_SHOWNOACTIVATE = 4,
        SW_SHOW = 5, SW_MINIMIZE = 6, SW_SHOWMINNOACTIVE = 7, SW_SHOWNA = 8, SW_RESTORE = 9, SW_SHOWDEFAULT = 10,
        SW_FORCEMINIMIZE = 11;
    public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOZORDER = 0x4, SWP_NOREDRAW = 0x8,
        SWP_NOACTIVATE = 0x10, SWP_FRAMECHANGED = 0x20, SWP_SHOWWINDOW = 0x40, SWP_HIDEWINDOW = 0x80;
    public const uint HWND_TOP = 0, HWND_BOTTOM = 1, HWND_TOPMOST = 0xFFFFFFFF, HWND_NOTOPMOST = 0xFFFFFFFE,
        HWND_BROADCAST = 0xFFFF, HWND_MESSAGE = 0xFFFFFFFD;
    public const uint DesktopHandle = 0x10010;
    public const uint PM_NOREMOVE = 0, PM_REMOVE = 1;
    public const uint ERROR_INVALID_WINDOW_HANDLE = 1400, ERROR_CLASS_ALREADY_EXISTS = 1410,
        ERROR_CLASS_DOES_NOT_EXIST = 1411, ERROR_CANNOT_FIND_WND_CLASS = 1407, ERROR_TLW_WITH_WSCHILD = 1406,
        ERROR_RESOURCE_NAME_NOT_FOUND = 1814, ERROR_RESOURCE_TYPE_NOT_FOUND = 1813;

    // ------------------------------------------------------------------ objects

    /// <summary>A registered window class (RegisterClass/RegisterClassEx or a system class like "BUTTON").</summary>
    public sealed class WndClass
    {
        public string Name = "";
        public ushort Atom;
        public uint Style, WndProc, Instance, Icon, Cursor, Background, MenuName, IconSm;
        public int ClsExtra, WndExtra;
        public bool Wide, System;
        public byte[] Extra = [];
    }

    /// <summary>A window. Position is relative to the parent's client area (children) or the screen (top-level).</summary>
    public sealed class Window
    {
        public uint Handle;
        public WndClass Class = null!;
        public uint Style, ExStyle, Id, Menu, Instance, Owner, WndProc, UserData, Font, OwnDc, Icon, IconSm;
        public string Text = "";
        public Window? Parent;
        public int X, Y, Width, Height;
        public bool Wide, Destroying, Destroyed;
        /// <summary>Set by DirectDraw in exclusive fullscreen mode: its picture covers the child windows, as on Windows.</summary>
        public bool ExclusiveFullscreen;
        public byte[] Extra = [];
        public readonly List<Window> Children = [];
        public bool NeedsPaint, NeedsErase;
        public G.GdiRect Update;
        public G.GdiBitmap Surface = null!;
        public readonly Dictionary<string, uint> Props = new(StringComparer.OrdinalIgnoreCase);
        public readonly ScrollInfo[] Scroll = [new(), new(), new()];
        public bool Visible => (Style & WS_VISIBLE) != 0;
        public bool IsChildWindow => (Style & WS_CHILD) != 0 && Parent != null;
        public (int l, int t, int r, int b) Insets => NcInsets(Style, ExStyle, !IsChildWindow && Menu != 0);
        public int ClientWidth { get { var i = Insets; return Math.Max(0, Width - i.l - i.r); } }
        public int ClientHeight { get { var i = Insets; return Math.Max(0, Height - i.t - i.b); } }
    }

    public sealed class ScrollInfo { public int Min, Max = 100, Page, Pos; public bool Visible = true; }

    public readonly record struct Msg(uint Hwnd, uint Message, uint WParam, uint LParam, uint Time, int X, int Y);

    public sealed class WinTimer { public uint Hwnd, Id, Proc, Interval; public long Due; }

    /// <summary>All window-manager state of the process.</summary>
    public sealed class UiState
    {
        public readonly Dictionary<string, WndClass> Classes = new(StringComparer.OrdinalIgnoreCase);
        public ushort NextAtom = 0xC000;
        public readonly List<Window> TopLevel = []; // z-order, topmost first
        public readonly LinkedList<Msg> Posted = new();
        public bool QuitPosted;
        public uint QuitCode;
        public readonly List<WinTimer> Timers = [];
        public uint NextTimerId = 0x7FF0;
        public uint Focus, Active, Capture, Cursor;
        public int CaretX, CaretY;
        public int CursorShow, CursorX = 960, CursorY = 540;
        public bool CursorWarped; // SetCursorPos was called while the cursor is hidden (relative mouse mode)
        public Msg Last;
        public readonly Dictionary<string, uint> RegisteredMessages = new(StringComparer.OrdinalIgnoreCase);
        public uint NextMessage = 0xC000;
        public readonly Dictionary<uint, Window> WindowDcs = new();
        public readonly HashSet<uint> AutoClosed = [];
        public bool ScreenshotTaken, CloseAfterDone;
        public long CloseAfterAt;
        public long FirstWindowTicks = -1;
        public readonly uint DefProcA, DefProcW, DefDlgA, DefDlgW, ControlProc;
        public readonly Dictionary<uint, DialogState> Dialogs = new();

        public UiState()
        {
            DefProcA = E.Api.Resolve("user32.dll", "DefWindowProcA", false);
            DefProcW = E.Api.Resolve("user32.dll", "DefWindowProcW", false);
            DefDlgA = E.Api.Resolve("user32.dll", "DefDlgProcA", false);
            DefDlgW = E.Api.Resolve("user32.dll", "DefDlgProcW", false);
            ControlProc = E.Api.Resolve(PseudoDll, "ControlWindowProc", false);
            foreach (var name in new[] { "BUTTON", "EDIT", "STATIC", "LISTBOX", "COMBOBOX", "SCROLLBAR", "MDICLIENT", "ComboLBox" })
                Classes[name] = new WndClass { Name = name, Atom = NextAtom++, WndProc = ControlProc, Wide = true, System = true, Style = CS_PARENTDC, Cursor = 1 };
            Classes["#32770"] = new WndClass { Name = "#32770", Atom = 0x8002, WndProc = DefDlgW, Wide = true, System = true, WndExtra = 30, Background = 16 };
        }
    }

    /// <summary>Pseudo DLL for internal window procedures that guest code may call (subclassed controls).</summary>
    public const string PseudoDll = "sharp86-user32.dll";

    public static UiState Ui
    {
        get
        {
            if (!E.State.TryGetValue("user32.ui", out var s)) E.State["user32.ui"] = s = new UiState();
            return (UiState)s;
        }
    }

    public static void Trace(string message) { if (E.Options.Trace) E.Log("[user32] " + message); }

    /// <summary>Registers a system window class served by the built-in control procedure (e.g. comctl32's controls).</summary>
    public static void RegisterSystemClass(string name)
    {
        var ui = Ui;
        if (ui.Classes.ContainsKey(name)) return;
        ui.Classes[name] = new WndClass { Name = name, Atom = ui.NextAtom++, WndProc = ui.ControlProc, Wide = true, System = true, Style = CS_PARENTDC, Cursor = 1 };
    }

    // ------------------------------------------------------------------ lookups

    public static Window? Win(uint hwnd) => E.Handles.Get(hwnd) is Window { Destroyed: false } w ? w : null;

    public static WndClass? FindClass(uint namePtr, bool wide)
    {
        if (namePtr == 0) return null;
        if ((namePtr >> 16) == 0) return Ui.Classes.Values.FirstOrDefault(c => c.Atom == (ushort)namePtr);
        return Ui.Classes.GetValueOrDefault(wide ? U(namePtr) : A(namePtr));
    }

    public static Window TopLevelOf(Window w) { while (w.IsChildWindow) w = w.Parent!; return w; }

    public static IEnumerable<Window> Siblings(Window w) => w.IsChildWindow ? w.Parent!.Children : Ui.TopLevel;

    /// <summary>All windows, parents before children, in z-order.</summary>
    public static IEnumerable<Window> AllWindows()
    {
        foreach (var t in Ui.TopLevel.ToArray())
            foreach (var w in Tree(t)) yield return w;
    }

    public static IEnumerable<Window> Tree(Window w)
    {
        yield return w;
        foreach (var c in w.Children.ToArray())
            foreach (var d in Tree(c)) yield return d;
    }

    /// <summary>True if the window and all its parents are visible.</summary>
    public static bool ReallyVisible(Window w)
    {
        for (Window? p = w; p != null; p = p.IsChildWindow ? p.Parent : null) if (!p.Visible) return false;
        return true;
    }

    // ------------------------------------------------------------------ geometry

    /// <summary>Non-client border sizes as on Windows 10 (caption 23, sizing frame 8, menu bar 20).</summary>
    public static (int l, int t, int r, int b) NcInsets(uint style, uint exStyle, bool hasMenu)
    {
        int border = 0;
        if ((style & WS_THICKFRAME) != 0) border = 8;
        else if ((style & WS_DLGFRAME) != 0 || (exStyle & WS_EX_DLGMODALFRAME) != 0) border = 3;
        else if ((style & WS_BORDER) != 0) border = 1;
        if ((exStyle & WS_EX_CLIENTEDGE) != 0) border += 2;
        if ((exStyle & WS_EX_STATICEDGE) != 0) border += 1;
        int top = border + ((style & WS_CAPTION) == WS_CAPTION ? 23 : 0) + (hasMenu ? 20 : 0);
        int right = border + ((style & WS_VSCROLL) != 0 ? 17 : 0);
        int bottom = border + ((style & WS_HSCROLL) != 0 ? 17 : 0);
        return (border, top, right, bottom);
    }

    /// <summary>Screen position of the window's top-left corner.</summary>
    public static (int x, int y) WindowOrigin(Window w)
    {
        if (!w.IsChildWindow) return (w.X, w.Y);
        var (px, py) = ClientOrigin(w.Parent!);
        return (px + w.X, py + w.Y);
    }

    /// <summary>Screen position of the window's client area.</summary>
    public static (int x, int y) ClientOrigin(Window w)
    {
        var (x, y) = WindowOrigin(w);
        var i = w.Insets;
        return (x + i.l, y + i.t);
    }

    public static G.GdiRect ClientRect(Window w) => new(0, 0, w.ClientWidth, w.ClientHeight);

    /// <summary>Creates or resizes the off-screen surface to the client size, keeping its content.</summary>
    public static void EnsureSurface(Window w)
    {
        int cw = Math.Max(1, w.ClientWidth), ch = Math.Max(1, w.ClientHeight);
        if (w.Surface == null)
        {
            w.Surface = new G.GdiBitmap { Width = cw, Height = ch, Planes = 1, BitsPerPixel = 32, IsStock = true };
            w.Surface.Handle = E.Handles.Add(w.Surface);
            Array.Fill(w.Surface.EnsurePixels(), 0xFFFFFFFFu);
            return;
        }
        var s = w.Surface;
        if (s.Width == cw && s.Height == ch) return;
        var old = s.EnsurePixels();
        var px = new uint[cw * ch];
        Array.Fill(px, 0xFFFFFFFFu);
        for (int y = 0; y < Math.Min(ch, s.Height); y++)
            Array.Copy(old, y * s.Width, px, y * cw, Math.Min(cw, s.Width));
        s.Pixels = px;
        s.Width = cw;
        s.Height = ch;
    }

    // ------------------------------------------------------------------ calling window procedures

    /// <summary>Calls a window procedure; built-in procedures run directly in .NET.</summary>
    public static uint CallProc(uint proc, Window? w, uint hwnd, uint msg, uint wp, uint lp, bool callerWide)
    {
        var ui = Ui;
        if (proc == ui.DefProcA || proc == ui.DefProcW) return DefWindowProcCore(hwnd, msg, wp, lp, callerWide);
        if (proc == ui.ControlProc) return ControlProcCore(hwnd, msg, wp, lp, callerWide);
        if (proc == ui.DefDlgA || proc == ui.DefDlgW) return DefDlgProcCore(hwnd, msg, wp, lp, callerWide);
        if (proc == 0) return 0;
        return E.CallGuest(proc, hwnd, msg, wp, lp);
    }

    /// <summary>SendMessage: calls the window procedure directly, converting text between ANSI and UTF-16 if needed.</summary>
    public static uint Send(Window w, uint msg, uint wp, uint lp, bool? callerWide = null)
    {
        if (w.Destroyed) return 0;
        if (!HasHooks(WH_CALLWNDPROC) && !HasHooks(WH_CALLWNDPROCRET)) return SendCore(w, msg, wp, lp, callerWide);
        if (HasHooks(WH_CALLWNDPROC))
        {
            uint cwp = E.ProcessHeap.Alloc(16); // CWPSTRUCT: lParam, wParam, message, hwnd
            M.Write32(cwp, lp); M.Write32(cwp + 4, wp); M.Write32(cwp + 8, msg); M.Write32(cwp + 12, w.Handle);
            CallHooks(WH_CALLWNDPROC, 0, 1, cwp);
            E.ProcessHeap.Free(cwp);
            if (w.Destroyed) return 0;
        }
        uint result = SendCore(w, msg, wp, lp, callerWide);
        if (HasHooks(WH_CALLWNDPROCRET))
        {
            uint ret = E.ProcessHeap.Alloc(20); // CWPRETSTRUCT: lResult, lParam, wParam, message, hwnd
            M.Write32(ret, result); M.Write32(ret + 4, lp); M.Write32(ret + 8, wp); M.Write32(ret + 12, msg); M.Write32(ret + 16, w.Handle);
            CallHooks(WH_CALLWNDPROCRET, 0, 1, ret);
            E.ProcessHeap.Free(ret);
        }
        return result;
    }

    static uint SendCore(Window w, uint msg, uint wp, uint lp, bool? callerWide)
    {
        bool cw = callerWide ?? w.Wide;
        var ui = Ui;
        uint proc = w.WndProc;
        bool builtin = proc == ui.DefProcA || proc == ui.DefProcW || proc == ui.ControlProc || proc == ui.DefDlgA || proc == ui.DefDlgW;
        if (builtin || cw == w.Wide) return CallProc(proc, w, w.Handle, msg, wp, lp, builtin ? cw : w.Wide);

        switch (msg)
        {
            case WM_SETTEXT when lp != 0:
            {
                string s = cw ? U(lp) : A(lp);
                uint tmp = AllocText(s, w.Wide);
                try { return CallProc(proc, w, w.Handle, msg, wp, tmp, w.Wide); }
                finally { E.ProcessHeap.Free(tmp); }
            }
            case WM_GETTEXT when lp != 0 && wp > 0:
            {
                uint tmp = E.ProcessHeap.Alloc(wp * 2 + 2, true);
                try
                {
                    uint n = CallProc(proc, w, w.Handle, msg, wp, tmp, w.Wide);
                    string s = w.Wide ? M.ReadUtf16(tmp, (int)n) : A(tmp);
                    return (uint)WriteText(lp, s, wp, cw);
                }
                finally { E.ProcessHeap.Free(tmp); }
            }
            default:
                return CallProc(proc, w, w.Handle, msg, wp, lp, w.Wide);
        }
    }

    public static uint SendTo(uint hwnd, uint msg, uint wp, uint lp, bool callerWide)
    {
        if (hwnd == HWND_BROADCAST)
        {
            foreach (var t in Ui.TopLevel.ToArray()) Send(t, msg, wp, lp, callerWide);
            return 1;
        }
        var w = Win(hwnd);
        return w == null ? Fail(ERROR_INVALID_WINDOW_HANDLE) : Send(w, msg, wp, lp, callerWide);
    }

    public static uint AllocText(string s, bool wide)
    {
        if (wide) return E.AllocUtf16(s);
        uint p = E.ProcessHeap.Alloc((uint)s.Length + 1);
        E.WriteAnsiString(p, s);
        return p;
    }

    /// <summary>Copies text into a buffer of <paramref name="size"/> characters (truncated, terminated); returns the length.</summary>
    public static int WriteText(uint buf, string s, uint size, bool wide)
    {
        if (buf == 0 || size == 0) return 0;
        if (s.Length > size - 1) s = s[..(int)(size - 1)];
        if (wide) M.WriteUtf16(buf, s); else E.WriteAnsiString(buf, s);
        return s.Length;
    }

    public static string ReadText(uint p, bool wide) => p == 0 ? "" : wide ? U(p) : A(p);

    // ------------------------------------------------------------------ creating and destroying windows

    public static uint CreateWindowCore(uint exStyle, uint className, uint windowName, uint style, int x, int y,
        int width, int height, uint hParent, uint hMenu, uint hInstance, uint param, bool wide,
        Action<Window>? beforeCreate = null)
    {
        var ui = Ui;
        var cls = FindClass(className, wide);
        if (cls == null)
        {
            Trace($"CreateWindowEx: class {(className >> 16 == 0 ? "#" + className : ReadText(className, wide))} not registered");
            return Fail(ERROR_CANNOT_FIND_WND_CLASS);
        }
        Window? parent = null;
        if (hParent != 0 && hParent != DesktopHandle && hParent != HWND_MESSAGE)
        {
            parent = Win(hParent);
            if (parent == null) return Fail(ERROR_INVALID_WINDOW_HANDLE);
        }
        bool child = (style & WS_CHILD) != 0;
        if (child && parent == null) return Fail(ERROR_TLW_WITH_WSCHILD);
        uint owner = 0;
        if (!child)
        {
            owner = parent != null ? TopLevelOf(parent).Handle : 0;
            parent = null;
            style |= WS_CLIPSIBLINGS;
            if ((style & WS_POPUP) == 0) style |= WS_CAPTION;
        }

        if (x == CW_USEDEFAULT) { x = child ? 0 : 100 + 26 * (ui.TopLevel.Count % 8); y = child ? 0 : 100 + 26 * (ui.TopLevel.Count % 8); }
        if (width == CW_USEDEFAULT) { width = child ? 0 : 1024; height = child ? 0 : 768; }

        var w = new Window
        {
            Class = cls, Style = style & ~WS_VISIBLE, ExStyle = exStyle, Parent = parent, Owner = owner,
            X = x, Y = y, Width = Math.Max(0, width), Height = Math.Max(0, height),
            Instance = hInstance, WndProc = cls.WndProc, Wide = cls.System ? wide : cls.Wide,
            Extra = new byte[Math.Max(0, cls.WndExtra)], Text = ReadText(windowName, wide),
            Id = child ? hMenu : 0, Menu = child ? 0 : hMenu,
        };
        if (!child && w.Menu == 0 && cls.MenuName != 0) w.Menu = LoadMenuCore(hInstance, cls.MenuName, cls.Wide);
        w.Handle = E.Handles.Add(w);
        if (parent != null) parent.Children.Add(w); else ui.TopLevel.Insert(0, w);
        EnsureSurface(w);
        beforeCreate?.Invoke(w);
        if (ui.FirstWindowTicks < 0) ui.FirstWindowTicks = Environment.TickCount64;
        Trace($"CreateWindowEx(\"{cls.Name}\", \"{w.Text}\", style=0x{style:X8}, {x},{y} {width}x{height}) -> 0x{w.Handle:X}");

        // CREATESTRUCT: lpCreateParams, hInstance, hMenu, hwndParent, cy, cx, y, x, style, lpszName, lpszClass, dwExStyle
        uint cs = E.ProcessHeap.Alloc(48, true);
        uint nameCopy = AllocText(w.Text, w.Wide), classCopy = className >> 16 == 0 ? className : AllocText(cls.Name, w.Wide);
        uint[] fields = [param, hInstance, hMenu, hParent, (uint)w.Height, (uint)w.Width, (uint)y, (uint)x, style, nameCopy, classCopy, exStyle];
        for (int i = 0; i < fields.Length; i++) M.Write32(cs + (uint)i * 4, fields[i]);
        try
        {
            if (HasHooks(WH_CBT))
            {
                uint cbt = E.ProcessHeap.Alloc(8); // CBT_CREATEWND: lpcs, hwndInsertAfter
                M.Write32(cbt, cs);
                M.Write32(cbt + 4, HWND_TOP);
                bool veto = CallHooks(WH_CBT, HCBT_CREATEWND, w.Handle, cbt) != 0;
                E.ProcessHeap.Free(cbt);
                if (veto || w.Destroyed)
                {
                    Trace("  WH_CBT hook vetoed the window");
                    DestroyWindowCore(w, sendMessages: false);
                    return 0;
                }
                // the hook may change position and size in the CREATESTRUCT
                w.X = (int)M.Read32(cs + 28); w.Y = (int)M.Read32(cs + 24);
                w.Width = Math.Max(0, (int)M.Read32(cs + 20)); w.Height = Math.Max(0, (int)M.Read32(cs + 16));
                EnsureSurface(w);
            }
            if (Send(w, WM_NCCREATE, 0, cs) == 0 || w.Destroyed)
            {
                Trace("  WM_NCCREATE returned FALSE");
                DestroyWindowCore(w, sendMessages: false);
                return 0;
            }
            if ((int)Send(w, WM_CREATE, 0, cs) == -1 || w.Destroyed)
            {
                Trace("  WM_CREATE returned -1");
                if (!w.Destroyed) DestroyWindowCore(w);
                return 0;
            }
        }
        finally
        {
            E.ProcessHeap.Free(nameCopy);
            if (classCopy != className) E.ProcessHeap.Free(classCopy);
            E.ProcessHeap.Free(cs);
        }

        Send(w, WM_SIZE, 0, (uint)(w.ClientWidth & 0xFFFF) | ((uint)w.ClientHeight << 16));
        Send(w, WM_MOVE, 0, MoveParam(w));
        if (child && (exStyle & WS_EX_NOPARENTNOTIFY) == 0 && parent != null)
            Send(parent, WM_PARENTNOTIFY, WM_CREATE | (w.Id << 16), w.Handle);
        if ((style & WS_VISIBLE) != 0 && !w.Destroyed) ShowWindowCore(w, SW_SHOW);
        if ((style & WS_MAXIMIZE) != 0) w.Style |= WS_MAXIMIZE;
        return w.Destroyed ? 0 : w.Handle;
    }

    static uint MoveParam(Window w)
    {
        var (cx, cy) = ClientOrigin(w);
        if (w.IsChildWindow) { var (px, py) = ClientOrigin(w.Parent!); cx -= px; cy -= py; }
        return (uint)(cx & 0xFFFF) | ((uint)(cy & 0xFFFF) << 16);
    }

    public static void DestroyWindowCore(Window w, bool sendMessages = true)
    {
        if (w.Destroying || w.Destroyed) return;
        w.Destroying = true;
        var ui = Ui;
        Trace($"DestroyWindow(0x{w.Handle:X} \"{w.Text}\")");
        w.Style &= ~WS_VISIBLE;
        if (sendMessages && w.IsChildWindow && (w.ExStyle & WS_EX_NOPARENTNOTIFY) == 0)
            Send(w.Parent!, WM_PARENTNOTIFY, WM_DESTROY | (w.Id << 16), w.Handle);
        if (sendMessages && HasHooks(WH_CBT)) CallHooks(WH_CBT, HCBT_DESTROYWND, w.Handle, 0);
        if (sendMessages) Send(w, WM_DESTROY, 0, 0);
        foreach (var c in w.Children.ToArray()) DestroyWindowCore(c, sendMessages);
        foreach (var o in ui.TopLevel.Where(t => t.Owner == w.Handle).ToArray()) DestroyWindowCore(o, sendMessages);
        if (sendMessages) Send(w, WM_NCDESTROY, 0, 0);

        ui.Timers.RemoveAll(t => t.Hwnd == w.Handle);
        for (var n = ui.Posted.First; n != null;) { var next = n.Next; if (n.Value.Hwnd == w.Handle) ui.Posted.Remove(n); n = next; }
        if (ui.Focus == w.Handle) ui.Focus = 0;
        if (ui.Capture == w.Handle) ui.Capture = 0;
        if (w.IsChildWindow) w.Parent!.Children.Remove(w); else ui.TopLevel.Remove(w);
        if (ui.Active == w.Handle)
        {
            ui.Active = 0;
            var next = ui.TopLevel.FirstOrDefault(t => t.Visible);
            if (next != null) Activate(next);
        }
        foreach (var dc in ui.WindowDcs.Where(kv => kv.Value == w).Select(kv => kv.Key).ToArray())
        {
            ui.WindowDcs.Remove(dc);
            E.Handles.Close(dc);
        }
        w.Destroyed = true;
        E.Handles.Close(w.Handle);
    }

    // ------------------------------------------------------------------ showing, activating, moving

    public static bool ShowWindowCore(Window w, int cmd)
    {
        bool was = w.Visible;
        bool show = cmd != SW_HIDE;
        switch (cmd)
        {
            case SW_SHOWMINIMIZED or SW_MINIMIZE or SW_SHOWMINNOACTIVE or SW_FORCEMINIMIZE:
                w.Style = (w.Style | WS_MINIMIZE) & ~WS_MAXIMIZE; break;
            case SW_MAXIMIZE:
                w.Style = (w.Style | WS_MAXIMIZE) & ~WS_MINIMIZE; break;
            case SW_SHOWNORMAL or SW_RESTORE or SW_SHOWDEFAULT:
                w.Style &= ~(WS_MINIMIZE | WS_MAXIMIZE); break;
        }
        if (show != was)
        {
            Send(w, WM_SHOWWINDOW, show ? 1u : 0u, 0);
            if (w.Destroyed) return was;
            if (show) w.Style |= WS_VISIBLE; else w.Style &= ~WS_VISIBLE;
            if (show) foreach (var d in Tree(w)) Invalidate(d, null, true);
        }
        if (show && !w.IsChildWindow && cmd is not (SW_SHOWNA or SW_SHOWNOACTIVATE or SW_SHOWMINNOACTIVE)) Activate(w);
        if (!show && Ui.Active == w.Handle)
        {
            Ui.Active = 0;
            var next = Ui.TopLevel.FirstOrDefault(t => t.Visible && t != w);
            if (next != null) Activate(next);
        }
        return was;
    }

    public static void Activate(Window w)
    {
        var ui = Ui;
        w = TopLevelOf(w);
        if (ui.Active == w.Handle) return;
        uint old = ui.Active;
        if (HasHooks(WH_CBT))
        {
            uint act = E.ProcessHeap.Alloc(8); // CBTACTIVATESTRUCT: fMouse, hWndActive
            M.Write32(act, 0);
            M.Write32(act + 4, old);
            bool veto = CallHooks(WH_CBT, HCBT_ACTIVATE, w.Handle, act) != 0;
            E.ProcessHeap.Free(act);
            if (veto || w.Destroyed) return;
        }
        if (Win(old) is { } o)
        {
            Send(o, WM_NCACTIVATE, 0, 0);
            Send(o, WM_ACTIVATE, 0, w.Handle);
        }
        ui.Active = w.Handle;
        ui.TopLevel.Remove(w);
        ui.TopLevel.Insert(0, w);
        if (old == 0) Send(w, WM_ACTIVATEAPP, 1, 0);
        Send(w, WM_NCACTIVATE, 1, 0);
        Send(w, WM_ACTIVATE, 1, old);
    }

    public static uint SetFocusCore(uint hwnd)
    {
        var ui = Ui;
        uint old = ui.Focus;
        if (old == hwnd) return old;
        if (CbtVetoes(HCBT_SETFOCUS, hwnd, old)) return old;
        if (hwnd != 0 && Win(hwnd) is { } nw) Activate(nw);
        if (Win(old) is { } ow) Send(ow, WM_KILLFOCUS, hwnd, 0);
        ui.Focus = hwnd;
        if (Win(hwnd) is { } w) Send(w, WM_SETFOCUS, old, 0);
        return old;
    }

    /// <summary>SetWindowPos: moves/resizes and sends WM_WINDOWPOSCHANGING/CHANGED (DefWindowProc turns it into WM_MOVE/WM_SIZE).</summary>
    public static bool SetWindowPosCore(Window w, uint after, int x, int y, int cx, int cy, uint flags)
    {
        if ((flags & SWP_NOMOVE) != 0) { x = w.X; y = w.Y; }
        if ((flags & SWP_NOSIZE) != 0) { cx = w.Width; cy = w.Height; }
        // WINDOWPOS: hwnd, hwndInsertAfter, x, y, cx, cy, flags
        uint wp = E.ProcessHeap.Alloc(28, true);
        uint[] f = [w.Handle, after, (uint)x, (uint)y, (uint)cx, (uint)cy, flags];
        for (int i = 0; i < f.Length; i++) M.Write32(wp + (uint)i * 4, f[i]);
        try
        {
            Send(w, WM_WINDOWPOSCHANGING, 0, wp);
            if (w.Destroyed) return false;
            x = (int)M.Read32(wp + 8); y = (int)M.Read32(wp + 12);
            cx = Math.Max(0, (int)M.Read32(wp + 16)); cy = Math.Max(0, (int)M.Read32(wp + 20));
            bool moved = x != w.X || y != w.Y, sized = cx != w.Width || cy != w.Height;
            w.X = x; w.Y = y; w.Width = cx; w.Height = cy;
            EnsureSurface(w);
            if ((flags & SWP_NOZORDER) == 0)
            {
                var list = w.IsChildWindow ? w.Parent!.Children : Ui.TopLevel;
                list.Remove(w);
                if (after == HWND_BOTTOM) list.Add(w);
                else if (after is HWND_TOP or HWND_TOPMOST or HWND_NOTOPMOST || Win(after) is not { } a || !list.Contains(a)) list.Insert(0, w);
                else list.Insert(list.IndexOf(a) + 1, w);
            }
            uint outFlags = flags | (moved ? 0 : SWP_NOMOVE) | (sized ? 0 : SWP_NOSIZE);
            M.Write32(wp + 24, outFlags);
            if ((flags & SWP_SHOWWINDOW) != 0) ShowWindowCore(w, (flags & SWP_NOACTIVATE) != 0 ? SW_SHOWNA : SW_SHOW);
            if ((flags & SWP_HIDEWINDOW) != 0) ShowWindowCore(w, SW_HIDE);
            Send(w, WM_WINDOWPOSCHANGED, 0, wp);
            if (sized && (flags & SWP_NOREDRAW) == 0) Invalidate(w, null, true);
            return true;
        }
        finally { E.ProcessHeap.Free(wp); }
    }

    // ------------------------------------------------------------------ painting

    public static void Invalidate(Window w, G.GdiRect? rect, bool erase)
    {
        var client = ClientRect(w);
        var r = rect is { } rr ? rr.Normalized().Intersect(client) : client;
        if (r.IsEmpty) return;
        w.Update = w.NeedsPaint && !w.Update.IsEmpty
            ? new G.GdiRect(Math.Min(w.Update.Left, r.Left), Math.Min(w.Update.Top, r.Top), Math.Max(w.Update.Right, r.Right), Math.Max(w.Update.Bottom, r.Bottom))
            : r;
        w.NeedsPaint = true;
        w.NeedsErase |= erase;
    }

    public static void Validate(Window w, G.GdiRect? rect)
    {
        if (rect is { } r)
        {
            r = r.Normalized();
            if (!(r.Left <= w.Update.Left && r.Top <= w.Update.Top && r.Right >= w.Update.Right && r.Bottom >= w.Update.Bottom)) return;
        }
        w.NeedsPaint = false;
        w.NeedsErase = false;
        w.Update = default;
    }

    /// <summary>Returns a DC that draws into the window's client area (the class's own DC for CS_OWNDC).</summary>
    public static uint GetWindowDcHandle(Window w)
    {
        var ui = Ui;
        bool own = (w.Class.Style & (CS_OWNDC | CS_CLASSDC)) != 0;
        if (own && w.OwnDc != 0) return w.OwnDc;
        var dc = new G.GdiDc();
        G.State.InitDcDefaults(dc, w.Surface);
        if (w.Font != 0 && E.Handles.Get(w.Font) is G.GdiFont f) dc.S.Font = f;
        dc.Handle = E.Handles.Add(dc);
        ui.WindowDcs[dc.Handle] = w;
        if (own) w.OwnDc = dc.Handle;
        return dc.Handle;
    }

    public static int ReleaseDcCore(uint hdc)
    {
        var ui = Ui;
        if (!ui.WindowDcs.TryGetValue(hdc, out var w)) return hdc == G.ScreenDcHandle ? 1 : 0;
        if (w.OwnDc == hdc) return 1;
        ui.WindowDcs.Remove(hdc);
        E.Handles.Close(hdc);
        return 1;
    }

    /// <summary>BeginPaint: DC for the window, WM_ERASEBKGND if needed, PAINTSTRUCT, and validation.</summary>
    public static uint BeginPaintCore(Window w, uint ps)
    {
        uint hdc = GetWindowDcHandle(w);
        var rc = w.NeedsPaint ? w.Update : default;
        bool erase = w.NeedsErase;
        w.NeedsPaint = false;
        w.NeedsErase = false;
        w.Update = default;
        bool fErase = erase && Send(w, WM_ERASEBKGND, hdc, 0) == 0;
        if (ps != 0)
        {
            M.Fill(ps, 0, 64);
            M.Write32(ps, hdc);
            M.Write32(ps + 4, fErase ? 1u : 0u);
            G.WriteRect(ps + 8, rc);
        }
        return hdc;
    }

    // ------------------------------------------------------------------ the message queue

    public static void Post(uint hwnd, uint msg, uint wp, uint lp)
    {
        var ui = Ui;
        ui.Posted.AddLast(new Msg(hwnd, msg, wp, lp, E.TickCount, ui.CursorX, ui.CursorY));
    }

    public static void WriteMsg(uint p, Msg m)
    {
        if (p == 0) return;
        uint[] f = [m.Hwnd, m.Message, m.WParam, m.LParam, m.Time, (uint)m.X, (uint)m.Y];
        for (int i = 0; i < f.Length; i++) M.Write32(p + (uint)i * 4, f[i]);
    }

    public static Msg ReadMsg(uint p) => new(M.Read32(p), M.Read32(p + 4), M.Read32(p + 8), M.Read32(p + 12),
        M.Read32(p + 16), (int)M.Read32(p + 20), (int)M.Read32(p + 24));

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
            if (HwndOk(n.Value.Hwnd) && InRange(n.Value.Message))
            {
                m = n.Value;
                if (remove)
                {
                    ui.Posted.Remove(n);
                    if (m.Message is >= 0x100 and <= 0x2FF) Trace($"input message 0x{m.Message:X} taken for 0x{m.Hwnd:X} (lParam 0x{m.LParam:X})");
                }
                ui.Last = m;
                return true;
            }
        if (ui.QuitPosted)
        {
            m = new Msg(0, WM_QUIT, ui.QuitCode, 0, E.TickCount, ui.CursorX, ui.CursorY);
            if (remove) ui.QuitPosted = false;
            ui.Last = m;
            return true;
        }
        if (InRange(WM_PAINT))
            foreach (var w in AllWindows())
                if (w.NeedsPaint && ReallyVisible(w) && HwndOk(w.Handle))
                {
                    m = new Msg(w.Handle, WM_PAINT, 0, 0, E.TickCount, ui.CursorX, ui.CursorY);
                    ui.Last = m;
                    return true;
                }
        if (InRange(WM_TIMER))
        {
            long now = Environment.TickCount64;
            foreach (var t in ui.Timers.OrderBy(t => t.Due))
                if (t.Due <= now && HwndOk(t.Hwnd))
                {
                    m = new Msg(t.Hwnd, WM_TIMER, t.Id, t.Proc, E.TickCount, ui.CursorX, ui.CursorY);
                    if (remove) t.Due = now + Math.Max(10, t.Interval);
                    ui.Last = m;
                    return true;
                }
        }
        m = default;
        return false;
    }

    public static bool IsDescendant(Window w, uint ancestor)
    {
        for (var p = w; p.IsChildWindow; p = p.Parent!) if (p.Parent!.Handle == ancestor) return true;
        return false;
    }

    /// <summary>GetMessage: waits for a message. In a headless run nobody can close the windows, so when the
    /// program waits with nothing left that could produce a message, Sharp86 closes its main window (WM_CLOSE).</summary>
    public static Msg WaitMessageCore(uint hwnd, uint min, uint max, bool remove = true, Func<bool>? idle = null)
    {
        var ui = Ui;
        while (true)
        {
            if (TryGetMessage(hwnd, min, max, remove, out var m)) return m;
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
            if (E.Async.Active && E.Async.WaitUntil(() => ui.Posted.Count > 0 || ui.QuitPosted, 1000)) continue;
            if (!(idle ?? OnIdle)())
            {
                E.Log("sharp86: GetMessage would wait forever (no windows, timers or posted messages left) – ending the program.");
                throw new ProcessExitException(0);
            }
        }
    }

    static long CloseAfterDeadline()
    {
        var ui = Ui;
        uint ms = E.Options.CloseAfterMs;
        if (ms == 0 || ui.CloseAfterDone || ui.FirstWindowTicks < 0) return long.MaxValue;
        return ui.FirstWindowTicks + ms;
    }

    static void CheckCloseAfter()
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
        if (CloseAfterDeadline() > Environment.TickCount64) return;
        ui.CloseAfterDone = true;
        ui.CloseAfterAt = Environment.TickCount64;
        TakeScreenshot();
        var main = ui.TopLevel.FirstOrDefault(t => t.Owner == 0 && t.Visible) ?? ui.TopLevel.FirstOrDefault();
        if (main == null) return;
        E.Log($"sharp86: --close-after reached – closing \"{main.Text}\" (WM_CLOSE).");
        ui.AutoClosed.Add(main.Handle);
        Post(main.Handle, WM_CLOSE, 0, 0);
    }

    public static bool OnIdle()
    {
        var ui = Ui;
        TakeScreenshot();
        var target = ui.TopLevel.FirstOrDefault(t => t.Visible && !ui.AutoClosed.Contains(t.Handle))
            ?? ui.TopLevel.FirstOrDefault(t => !ui.AutoClosed.Contains(t.Handle));
        if (target == null) return false;
        ui.AutoClosed.Add(target.Handle);
        E.Log($"sharp86: \"{target.Text}\" waits for user input, which a headless run cannot provide – closing the window (WM_CLOSE).");
        Post(target.Handle, WM_CLOSE, 0, 0);
        return true;
    }

    public static uint DispatchCore(Msg m, bool wide)
    {
        if (m.Message == WM_TIMER && m.LParam != 0)
            return E.CallGuest(m.LParam, m.Hwnd, WM_TIMER, m.WParam, E.TickCount);
        var w = Win(m.Hwnd);
        if (w == null) return 0;
        uint r = Send(w, m.Message, m.WParam, m.LParam, wide);
        return r;
    }

    public static uint SetTimerCore(uint hwnd, uint id, uint ms, uint proc)
    {
        var ui = Ui;
        if (hwnd != 0 && Win(hwnd) == null) return Fail(ERROR_INVALID_WINDOW_HANDLE);
        if (hwnd == 0)
        {
            var existing = id != 0 ? ui.Timers.FirstOrDefault(t => t.Hwnd == 0 && t.Id == id) : null;
            if (existing == null) id = ui.NextTimerId++;
        }
        ui.Timers.RemoveAll(t => t.Hwnd == hwnd && t.Id == id);
        ui.Timers.Add(new WinTimer { Hwnd = hwnd, Id = id, Proc = proc, Interval = Math.Max(10, ms), Due = Environment.TickCount64 + Math.Max(10, ms) });
        return hwnd == 0 ? id : (id == 0 ? 1 : id);
    }

    // ------------------------------------------------------------------ window longs

    public static uint GetLong(Window w, int index)
    {
        if (index >= 0)
        {
            if (index + 4 > w.Extra.Length) return Fail(1413); // ERROR_INVALID_INDEX
            return BitConverter.ToUInt32(w.Extra, index);
        }
        return index switch
        {
            GWL_WNDPROC => w.WndProc,
            GWL_HINSTANCE => w.Instance,
            GWL_HWNDPARENT => w.IsChildWindow ? w.Parent!.Handle : w.Owner,
            GWL_ID => w.Id,
            GWL_STYLE => w.Style,
            GWL_EXSTYLE => w.ExStyle,
            GWL_USERDATA => w.UserData,
            _ => Fail(1413),
        };
    }

    public static uint SetLong(Window w, int index, uint value, bool wide)
    {
        uint old = GetLong(w, index);
        if (index >= 0)
        {
            if (index + 4 > w.Extra.Length) return Fail(1413);
            BitConverter.TryWriteBytes(w.Extra.AsSpan(index), value);
            return old;
        }
        switch (index)
        {
            case GWL_WNDPROC: w.WndProc = value; w.Wide = wide; break;
            case GWL_HINSTANCE: w.Instance = value; break;
            case GWL_HWNDPARENT: if (!w.IsChildWindow) w.Owner = value; break;
            case GWL_ID: w.Id = value; break;
            case GWL_STYLE:
                bool vis = w.Visible;
                w.Style = value;
                if (vis != w.Visible) { if (w.Visible) Invalidate(w, null, true); }
                EnsureSurface(w);
                break;
            case GWL_EXSTYLE: w.ExStyle = value; EnsureSurface(w); break;
            case GWL_USERDATA: w.UserData = value; break;
            default: return Fail(1413);
        }
        E.LastError = 0;
        return old;
    }

    public const int GCL_MENUNAME = -8, GCL_HBRBACKGROUND = -10, GCL_HCURSOR = -12, GCL_HICON = -14,
        GCL_HMODULE = -16, GCL_CBWNDEXTRA = -18, GCL_CBCLSEXTRA = -20, GCL_WNDPROC = -24, GCL_STYLE = -26,
        GCW_ATOM = -32, GCL_HICONSM = -34;

    public static uint GetClassLongCore(WndClass c, int index)
    {
        if (index >= 0) return index + 4 <= c.Extra.Length ? BitConverter.ToUInt32(c.Extra, index) : Fail(1413);
        return index switch
        {
            GCL_MENUNAME => c.MenuName, GCL_HBRBACKGROUND => c.Background, GCL_HCURSOR => c.Cursor,
            GCL_HICON => c.Icon, GCL_HMODULE => c.Instance, GCL_CBWNDEXTRA => (uint)c.WndExtra,
            GCL_CBCLSEXTRA => (uint)c.ClsExtra, GCL_WNDPROC => c.WndProc, GCL_STYLE => c.Style,
            GCW_ATOM => c.Atom, GCL_HICONSM => c.IconSm, _ => Fail(1413),
        };
    }

    public static uint SetClassLongCore(WndClass c, int index, uint v)
    {
        uint old = GetClassLongCore(c, index);
        if (index >= 0)
        {
            if (index + 4 > c.Extra.Length) return Fail(1413);
            BitConverter.TryWriteBytes(c.Extra.AsSpan(index), v);
            return old;
        }
        switch (index)
        {
            case GCL_MENUNAME: c.MenuName = v; break;
            case GCL_HBRBACKGROUND: c.Background = v; break;
            case GCL_HCURSOR: c.Cursor = v; break;
            case GCL_HICON: c.Icon = v; break;
            case GCL_HMODULE: c.Instance = v; break;
            case GCL_WNDPROC: c.WndProc = v; break;
            case GCL_STYLE: c.Style = v; break;
            case GCL_HICONSM: c.IconSm = v; break;
            default: return Fail(1413);
        }
        return old;
    }

    // ------------------------------------------------------------------ class registration

    /// <summary>
    /// Common part of RegisterClass(Ex)A/W. <paramref name="p"/> points to the WNDCLASS fields starting at
    /// "style"; <paramref name="ex"/> adds hIconSm at the end.
    /// WNDCLASS: style, lpfnWndProc, cbClsExtra, cbWndExtra, hInstance, hIcon, hCursor, hbrBackground, lpszMenuName, lpszClassName.
    /// </summary>
    public static ushort RegisterClassCore(uint p, bool ex, bool wide)
    {
        var ui = Ui;
        uint namePtr = M.Read32(p + 36);
        string name = (namePtr >> 16) == 0 ? "#" + namePtr : ReadText(namePtr, wide);
        if (ui.Classes.TryGetValue(name, out var existing) && !existing.System)
        {
            E.LastError = ERROR_CLASS_ALREADY_EXISTS;
            return 0;
        }
        var c = new WndClass
        {
            Name = name, Atom = ui.NextAtom++, Style = M.Read32(p), WndProc = M.Read32(p + 4),
            ClsExtra = Math.Clamp((int)M.Read32(p + 8), 0, 40), WndExtra = Math.Clamp((int)M.Read32(p + 12), 0, 40),
            Instance = M.Read32(p + 16), Icon = M.Read32(p + 20), Cursor = M.Read32(p + 24),
            Background = M.Read32(p + 28), MenuName = M.Read32(p + 32), IconSm = ex ? M.Read32(p + 40) : 0, Wide = wide,
        };
        c.Extra = new byte[c.ClsExtra];
        if (c.MenuName >> 16 != 0)
        {
            // keep a private copy of the menu name: the guest string may be on the stack
            c.MenuName = AllocText(ReadText(c.MenuName, wide), wide);
        }
        ui.Classes[name] = c;
        Trace($"RegisterClass(\"{name}\", proc=0x{c.WndProc:X8}) -> 0x{c.Atom:X4}");
        return c.Atom;
    }

    /// <summary>Common part of GetClassInfo(Ex)A/W: fills WNDCLASS fields starting at "style".</summary>
    public static bool GetClassInfoCore(uint className, uint p, bool ex, bool wide)
    {
        var c = FindClass(className, wide);
        if (c == null) return FailB(ERROR_CLASS_DOES_NOT_EXIST);
        uint[] f = [c.Style, c.WndProc, (uint)c.ClsExtra, (uint)c.WndExtra, c.Instance, c.Icon, c.Cursor, c.Background, c.MenuName, className];
        for (int i = 0; i < f.Length; i++) M.Write32(p + (uint)i * 4, f[i]);
        if (ex) M.Write32(p + 40, c.IconSm);
        return true;
    }

    // ------------------------------------------------------------------ helpers for enumeration and search

    public static IEnumerable<Window> ChildrenOf(uint hwnd) =>
        hwnd == 0 || hwnd == DesktopHandle ? Ui.TopLevel.ToArray() : Win(hwnd)?.Children.ToArray() ?? [];

    public static Window? FindWindowCore(uint parent, uint after, uint cls, uint title, bool wide)
    {
        var list = ChildrenOf(parent).ToList();
        int start = 0;
        if (after != 0) { int i = list.FindIndex(w => w.Handle == after); start = i < 0 ? list.Count : i + 1; }
        var c = cls != 0 ? FindClass(cls, wide) : null;
        if (cls != 0 && c == null) return null;
        string? t = title != 0 ? ReadText(title, wide) : null;
        for (int i = start; i < list.Count; i++)
        {
            var w = list[i];
            if (c != null && w.Class != c) continue;
            if (t != null && !string.Equals(w.Text, t, StringComparison.Ordinal)) continue;
            return w;
        }
        return null;
    }
}
