using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>
/// user32.dll (headless windows, messages, dialogs, hooks): headless window manager.
/// Windows are never shown on the Mac; each one draws into an off-screen bitmap (its client area),
/// so GDI output is real and can be saved with --screenshot. This file holds the constants and objects.
/// </summary>
[Dll("user32.dll")]
public static partial class User32
{
    public const uint MonitorHandle = 0x10001;

    public const uint DesktopObjectHandle = 0x10020;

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
        public Gdi32.GdiRect Update;
        public Gdi32.GdiBitmap Surface = null!;
        public readonly Dictionary<string, uint> Props = new(StringComparer.OrdinalIgnoreCase);
        public readonly ScrollInfo[] Scroll = [new(), new(), new()];
        public bool Visible => (Style & WS_VISIBLE) != 0;
        public bool IsChildWindow => (Style & WS_CHILD) != 0 && Parent != null;
        public (int l, int t, int r, int b) Insets => NcInsets(Style, ExStyle, !IsChildWindow && Menu != 0);
        public int ClientWidth
        {
            get
            {
                var i = Insets;
                return Math.Max(0, Width - i.l - i.r);
            }
        }
        public int ClientHeight
        {
            get
            {
                var i = Insets;
                return Math.Max(0, Height - i.t - i.b);
            }
        }
    }

    public sealed class ScrollInfo
    {
        public int Min, Max = 100, Page, Pos; public bool Visible = true;
    }

    public readonly record struct Msg(uint Hwnd, uint Message, uint WParam, uint LParam, uint Time, int X, int Y);

    public sealed class WinTimer
    {
        public uint Hwnd, Id, Proc, Interval; public long Due;
    }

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
            {
                Classes[name] = new WndClass { Name = name, Atom = NextAtom++, WndProc = ControlProc, Wide = true, System = true, Style = CS_PARENTDC, Cursor = 1 };
            }

            Classes["#32770"] = new WndClass { Name = "#32770", Atom = 0x8002, WndProc = DefDlgW, Wide = true, System = true, WndExtra = 30, Background = 16 };
        }
    }

    /// <summary>Pseudo DLL for internal window procedures that guest code may call (subclassed controls).</summary>
    public const string PseudoDll = "sharp86-user32.dll";

    public static UiState Ui
    {
        get
        {
            if (!E.State.TryGetValue("user32.ui", out var s))
            {
                E.State["user32.ui"] = s = new UiState();
            }

            return (UiState)s;
        }
    }

    public static void Trace(string message)
    {
        if (E.Options.Trace)
        {
            E.Log("[user32] " + message);
        }
    }

    /// <summary>Registers a system window class served by the built-in control procedure (e.g. comctl32's controls).</summary>
    public static void RegisterSystemClass(string name)
    {
        var ui = Ui;
        if (ui.Classes.ContainsKey(name))
        {
            return;
        }

        ui.Classes[name] = new WndClass { Name = name, Atom = ui.NextAtom++, WndProc = ui.ControlProc, Wide = true, System = true, Style = CS_PARENTDC, Cursor = 1 };
    }

    // ------------------------------------------------------------------ lookups

    public static Window? Win(uint hwnd) => E.Handles.Get(hwnd) is Window { Destroyed: false } w ? w : null;
}
