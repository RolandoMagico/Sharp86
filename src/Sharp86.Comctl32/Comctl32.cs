using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>comctl32.dll (control classes, image lists, property sheets): control classes, status bars, toolbars and property sheets.</summary>
[Dll("comctl32.dll")]
public static partial class Comctl32
{
    /// <summary>Window classes of the common controls (registered by InitCommonControls/InitCommonControlsEx).</summary>
    public static readonly string[] ControlClasses =
    [
        "msctls_progress32", "msctls_trackbar32", "msctls_updown32", "msctls_statusbar32", "msctls_hotkey32", "tooltips_class32",
        "SysListView32", "SysTreeView32", "SysTabControl32", "SysHeader32", "ToolbarWindow32", "ReBarWindow32", "ComboBoxEx32",
        "SysAnimate32", "SysDateTimePick32", "SysMonthCal32", "SysIPAddress32", "SysPager", "NativeFontCtl", "SysLink",
    ];

    public static bool Initialize()
    {
        foreach (var c in ControlClasses)
        {
            User32.RegisterSystemClass(c);
        }

        return true;
    }

    public static uint CreateStatus(uint style, string text, uint parent, uint id, bool wide)
    {
        Initialize();
        uint cls = User32.AllocText("msctls_statusbar32", wide), t = User32.AllocText(text, wide);
        try
        {
            var p = User32.Win(parent);
            int w = p?.ClientWidth ?? 640, h = p?.ClientHeight ?? 480;
            return User32.CreateWindowCore(0, cls, t, style | 0x40000000, 0, h - 22, w, 22, parent, id, 0, 0, wide);
        }
        finally
        {
            E.ProcessHeap.Free(cls);
            E.ProcessHeap.Free(t);
        }
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Creates a property sheet page.</summary>
    [Export]
    public static uint CreatePropertySheetPageA(uint page) => E.Handles.Add(new object());

    /// <summary>Creates a property sheet page.</summary>
    [Export]
    public static uint CreatePropertySheetPageW(uint page) => E.Handles.Add(new object());

    /// <summary>Creates a status bar at the bottom of a window.</summary>
    [Export]
    public static uint CreateStatusWindowA(uint style, uint text, uint parent, uint id) => CreateStatus(style, A(text), parent, id, false);

    /// <summary>Creates a status bar at the bottom of a window.</summary>
    [Export]
    public static uint CreateStatusWindowW(uint style, uint text, uint parent, uint id) => CreateStatus(style, U(text), parent, id, true);

    /// <summary>Creates a toolbar window.</summary>
    [Export]
    public static uint CreateToolbarEx(uint parent, uint style, uint id, int bitmaps, uint hInst, uint bitmapId, uint buttons, int numButtons, int dxButton, int dyButton, int dxBitmap, int dyBitmap, uint structSize)
    {
        Initialize();
        uint cls = User32.AllocText("ToolbarWindow32", false);
        try
        {
            return User32.CreateWindowCore(0, cls, 0, style | 0x40000000, 0, 0, User32.Win(parent)?.ClientWidth ?? 640, 28, parent, id, hInst, 0, false);
        }
        finally
        {
            E.ProcessHeap.Free(cls);
        }
    }

    /// <summary>Destroys a property sheet page.</summary>
    [Export]
    public static bool DestroyPropertySheetPage(uint page) => E.Handles.Close(page);

    /// <summary>Returns the comctl32 version (5.82, like the classic DLL without a manifest).</summary>
    [Export]
    public static uint DllGetVersion(uint info)
    {
        // DLLVERSIONINFO: cbSize, dwMajorVersion, dwMinorVersion, dwBuildNumber, dwPlatformID
        M.Write32(info + 4, 5);
        M.Write32(info + 8, 82);
        M.Write32(info + 12, 19041);
        M.Write32(info + 16, 2);
        return 0;
    }

    /// <summary>Returns the client area not covered by status bars and toolbars (the whole client area).</summary>
    [Export]
    public static void GetEffectiveClientRect(uint hwnd, uint rect, uint info) => User32.GetClientRect(hwnd, rect);

    /// <summary>Registers the common control window classes.</summary>
    [Export]
    [Ordinal(17)]
    public static void InitCommonControls() => Initialize();

    /// <summary>Registers the common control window classes.</summary>
    [Export]
    public static bool InitCommonControlsEx(uint icc) => Initialize();

    /// <summary>Sets the language of the common controls.</summary>
    [Export]
    public static void InitMUILanguage(uint lang)
    {
    }

    /// <summary>Shows a property sheet (not available headless: -1).</summary>
    [Export]
    public static int PropertySheetA(uint header) => -1;

    /// <summary>Shows a property sheet (not available headless: -1).</summary>
    [Export]
    public static int PropertySheetW(uint header) => -1;

    /// <summary>Requests mouse leave/hover notifications (no mouse input headless).</summary>
    [Export]
    public static bool _TrackMouseEvent(uint p) => true;
}
