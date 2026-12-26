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

    public const uint WM_NULL = 0x00;
    public const uint WM_CREATE = 0x01;
    public const uint WM_DESTROY = 0x02;
    public const uint WM_MOVE = 0x03;
    public const uint WM_SIZE = 0x05;
    public const uint WM_ACTIVATE = 0x06;
    public const uint WM_SETFOCUS = 0x07;
    public const uint WM_KILLFOCUS = 0x08;
    public const uint WM_ENABLE = 0x0A;
    public const uint WM_SETREDRAW = 0x0B;
    public const uint WM_SETTEXT = 0x0C;
    public const uint WM_GETTEXT = 0x0D;
    public const uint WM_GETTEXTLENGTH = 0x0E;
    public const uint WM_PAINT = 0x0F;
    public const uint WM_CLOSE = 0x10;
    public const uint WM_QUERYENDSESSION = 0x11;
    public const uint WM_QUIT = 0x12;
    public const uint WM_QUERYOPEN = 0x13;
    public const uint WM_ERASEBKGND = 0x14;
    public const uint WM_SHOWWINDOW = 0x18;
    public const uint WM_ACTIVATEAPP = 0x1C;
    public const uint WM_SETCURSOR = 0x20;
    public const uint WM_MOUSEACTIVATE = 0x21;
    public const uint WM_GETMINMAXINFO = 0x24;
    public const uint WM_DRAWITEM = 0x2B;
    public const uint WM_SETFONT = 0x30;
    public const uint WM_GETFONT = 0x31;
    public const uint WM_WINDOWPOSCHANGING = 0x46;
    public const uint WM_WINDOWPOSCHANGED = 0x47;
    public const uint WM_NOTIFYFORMAT = 0x55;
    public const uint WM_GETICON = 0x7F;
    public const uint WM_SETICON = 0x80;
    public const uint WM_NCCREATE = 0x81;
    public const uint WM_NCDESTROY = 0x82;
    public const uint WM_NCCALCSIZE = 0x83;
    public const uint WM_NCHITTEST = 0x84;
    public const uint WM_NCPAINT = 0x85;
    public const uint WM_NCACTIVATE = 0x86;
    public const uint WM_GETDLGCODE = 0x87;
    public const uint WM_KEYDOWN = 0x100;
    public const uint WM_KEYUP = 0x101;
    public const uint WM_CHAR = 0x102;
    public const uint WM_SYSKEYDOWN = 0x104;
    public const uint WM_SYSKEYUP = 0x105;
    public const uint WM_SYSCHAR = 0x106;
    public const uint WM_INITDIALOG = 0x110;
    public const uint WM_COMMAND = 0x111;
    public const uint WM_SYSCOMMAND = 0x112;
    public const uint WM_TIMER = 0x113;
    public const uint WM_HSCROLL = 0x114;
    public const uint WM_VSCROLL = 0x115;
    public const uint WM_INITMENU = 0x116;
    public const uint WM_CTLCOLORMSGBOX = 0x132;
    public const uint WM_CTLCOLOREDIT = 0x133;
    public const uint WM_CTLCOLORLISTBOX = 0x134;
    public const uint WM_CTLCOLORBTN = 0x135;
    public const uint WM_CTLCOLORDLG = 0x136;
    public const uint WM_CTLCOLORSCROLLBAR = 0x137;
    public const uint WM_CTLCOLORSTATIC = 0x138;
    public const uint WM_PARENTNOTIFY = 0x210;
    public const uint WM_USER = 0x400;

    public const uint WS_POPUP = 0x80000000;
    public const uint WS_CHILD = 0x40000000;
    public const uint WS_MINIMIZE = 0x20000000;
    public const uint WS_VISIBLE = 0x10000000;
    public const uint WS_DISABLED = 0x08000000;
    public const uint WS_CLIPSIBLINGS = 0x04000000;
    public const uint WS_CLIPCHILDREN = 0x02000000;
    public const uint WS_MAXIMIZE = 0x01000000;
    public const uint WS_CAPTION = 0x00C00000;
    public const uint WS_BORDER = 0x00800000;
    public const uint WS_DLGFRAME = 0x00400000;
    public const uint WS_VSCROLL = 0x00200000;
    public const uint WS_HSCROLL = 0x00100000;
    public const uint WS_SYSMENU = 0x00080000;
    public const uint WS_THICKFRAME = 0x00040000;
    public const uint WS_EX_DLGMODALFRAME = 0x1;
    public const uint WS_EX_NOPARENTNOTIFY = 0x4;
    public const uint WS_EX_TOPMOST = 0x8;
    public const uint WS_EX_TRANSPARENT = 0x20;
    public const uint WS_EX_CLIENTEDGE = 0x200;
    public const uint WS_EX_STATICEDGE = 0x20000;
    public const uint CS_OWNDC = 0x20;
    public const uint CS_CLASSDC = 0x40;
    public const uint CS_PARENTDC = 0x80;
    public const int CW_USEDEFAULT = unchecked((int)0x80000000);
    public const int GWL_WNDPROC = -4;
    public const int GWL_HINSTANCE = -6;
    public const int GWL_HWNDPARENT = -8;
    public const int GWL_ID = -12;
    public const int GWL_STYLE = -16;
    public const int GWL_EXSTYLE = -20;
    public const int GWL_USERDATA = -21;
    public const int SW_HIDE = 0;
    public const int SW_SHOWNORMAL = 1;
    public const int SW_SHOWMINIMIZED = 2;
    public const int SW_MAXIMIZE = 3;
    public const int SW_SHOWNOACTIVATE = 4;
    public const int SW_SHOW = 5;
    public const int SW_MINIMIZE = 6;
    public const int SW_SHOWMINNOACTIVE = 7;
    public const int SW_SHOWNA = 8;
    public const int SW_RESTORE = 9;
    public const int SW_SHOWDEFAULT = 10;
    public const int SW_FORCEMINIMIZE = 11;
    public const uint SWP_NOSIZE = 0x1;
    public const uint SWP_NOMOVE = 0x2;
    public const uint SWP_NOZORDER = 0x4;
    public const uint SWP_NOREDRAW = 0x8;
    public const uint SWP_NOACTIVATE = 0x10;
    public const uint SWP_FRAMECHANGED = 0x20;
    public const uint SWP_SHOWWINDOW = 0x40;
    public const uint SWP_HIDEWINDOW = 0x80;
    public const uint HWND_TOP = 0;
    public const uint HWND_BOTTOM = 1;
    public const uint HWND_TOPMOST = 0xFFFFFFFF;
    public const uint HWND_NOTOPMOST = 0xFFFFFFFE;
    public const uint HWND_BROADCAST = 0xFFFF;
    public const uint HWND_MESSAGE = 0xFFFFFFFD;
    public const uint DesktopHandle = 0x10010;
    public const uint PM_NOREMOVE = 0;
    public const uint PM_REMOVE = 1;
    public const uint ERROR_INVALID_WINDOW_HANDLE = 1400;
    public const uint ERROR_CLASS_ALREADY_EXISTS = 1410;
    public const uint ERROR_CLASS_DOES_NOT_EXIST = 1411;
    public const uint ERROR_CANNOT_FIND_WND_CLASS = 1407;
    public const uint ERROR_TLW_WITH_WSCHILD = 1406;
    public const uint ERROR_RESOURCE_NAME_NOT_FOUND = 1814;
    public const uint ERROR_RESOURCE_TYPE_NOT_FOUND = 1813;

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

    public readonly record struct Msg(uint Hwnd, uint Message, uint WParam, uint LParam, uint Time, int X, int Y);

    // ------------------------------------------------------------------ objects

    /// <summary>A registered window class (RegisterClass/RegisterClassEx or a system class like "BUTTON").</summary>
    public sealed class WndClass
    {
        public string Name = string.Empty;
        public ushort Atom;
        public uint Style;
        public uint WndProc;
        public uint Instance;
        public uint Icon;
        public uint Cursor;
        public uint Background;
        public uint MenuName;
        public uint IconSm;
        public int ClsExtra;
        public int WndExtra;
        public bool Wide;
        public bool System;
        public byte[] Extra = [];
    }

    /// <summary>A window. Position is relative to the parent's client area (children) or the screen (top-level).</summary>
    public sealed class Window
    {
        public readonly List<Window> Children = [];

        public readonly Dictionary<string, uint> Props = new(StringComparer.OrdinalIgnoreCase);
        public readonly ScrollInfo[] Scroll = [new(), new(), new()];

        public uint Handle;
        public WndClass Class = null!;
        public uint Style;
        public uint ExStyle;
        public uint Id;
        public uint Menu;
        public uint Instance;
        public uint Owner;
        public uint WndProc;
        public uint UserData;
        public uint Font;
        public uint OwnDc;
        public uint Icon;
        public uint IconSm;
        public string Text = string.Empty;
        public Window? Parent;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public bool Wide;
        public bool Destroying;
        public bool Destroyed;

        /// <summary>Set by DirectDraw in exclusive fullscreen mode: its picture covers the child windows, as on Windows.</summary>
        public bool ExclusiveFullscreen;
        public byte[] Extra = [];

        public bool NeedsPaint;
        public bool NeedsErase;
        public Gdi32.GdiRect Update;
        public Gdi32.GdiBitmap Surface = null!;
        public bool CopyParentPixels; // transparent button: show what the parent paints next

        public bool Visible => (this.Style & WS_VISIBLE) != 0;

        public bool IsChildWindow => (this.Style & WS_CHILD) != 0 && this.Parent != null;

        public (int L, int T, int R, int B) Insets => NcInsets(this.Style, this.ExStyle, !this.IsChildWindow && this.Menu != 0);

        public int ClientWidth
        {
            get
            {
                var i = this.Insets;
                return Math.Max(0, this.Width - i.L - i.R);
            }
        }

        public int ClientHeight
        {
            get
            {
                var i = this.Insets;
                return Math.Max(0, this.Height - i.T - i.B);
            }
        }
    }

    public sealed class ScrollInfo
    {
        public int Min;
        public int Max = 100;
        public int Page;
        public int Pos;
        public bool Visible = true;
    }

    public sealed class WinTimer
    {
        public uint Hwnd;
        public uint Id;
        public uint Proc;
        public uint Interval;
        public long Due;
    }

    /// <summary>All window-manager state of the process.</summary>
    public sealed class UiState
    {
        public readonly Dictionary<string, WndClass> Classes = new(StringComparer.OrdinalIgnoreCase);

        public readonly List<Window> TopLevel = []; // z-order, topmost first
        public readonly LinkedList<Msg> Posted = new();

        public readonly List<WinTimer> Timers = [];

        public readonly Dictionary<string, uint> RegisteredMessages = new(StringComparer.OrdinalIgnoreCase);

        public readonly Dictionary<uint, Window> WindowDcs = new();
        public readonly HashSet<uint> AutoClosed = [];

        public readonly uint DefProcA;
        public readonly uint DefProcW;
        public readonly uint DefDlgA;
        public readonly uint DefDlgW;
        public readonly uint ControlProc;
        public readonly Dictionary<uint, DialogState> Dialogs = new();

        public ushort NextAtom = 0xC000;

        public bool QuitPosted;
        public uint QuitCode;

        public uint NextTimerId = 0x7FF0;
        public uint Focus;
        public uint Active;
        public uint Capture;
        public uint Cursor;
        public int CaretX;
        public int CaretY;
        public int CursorShow;
        public int CursorX = 960;
        public int CursorY = 540;
        public bool CursorWarped; // SetCursorPos was called while the cursor is hidden (relative mouse mode)
        public Msg Last;

        public uint NextMessage = 0xC000;

        public bool ScreenshotTaken;
        public bool CloseAfterDone;
        public long CloseAfterAt;
        public long FirstWindowTicks = -1;

        public UiState()
        {
            this.DefProcA = E.Api.Resolve("user32.dll", "DefWindowProcA", false);
            this.DefProcW = E.Api.Resolve("user32.dll", "DefWindowProcW", false);
            this.DefDlgA = E.Api.Resolve("user32.dll", "DefDlgProcA", false);
            this.DefDlgW = E.Api.Resolve("user32.dll", "DefDlgProcW", false);
            this.ControlProc = E.Api.Resolve(PseudoDll, "ControlWindowProc", false);
            foreach (var name in new[] { "BUTTON", "EDIT", "STATIC", "LISTBOX", "COMBOBOX", "SCROLLBAR", "MDICLIENT", "ComboLBox" })
            {
                this.Classes[name] = new WndClass { Name = name, Atom = this.NextAtom++, WndProc = this.ControlProc, Wide = true, System = true, Style = CS_PARENTDC, Cursor = 1 };
            }

            this.Classes["#32770"] = new WndClass { Name = "#32770", Atom = 0x8002, WndProc = this.DefDlgW, Wide = true, System = true, WndExtra = 30, Background = 16 };
        }
    }
}
