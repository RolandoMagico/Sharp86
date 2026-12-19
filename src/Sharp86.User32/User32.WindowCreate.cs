using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: creating and destroying windows.</content>
public static partial class User32
{
    /// <summary>Non-client border sizes as on Windows 10 (caption 23, sizing frame 8, menu bar 20).</summary>
    public static (int L, int T, int R, int B) NcInsets(uint style, uint exStyle, bool hasMenu)
    {
        int border = 0;
        if ((style & WS_THICKFRAME) != 0)
        {
            border = 8;
        }
        else if ((style & WS_DLGFRAME) != 0 || (exStyle & WS_EX_DLGMODALFRAME) != 0)
        {
            border = 3;
        }
        else if ((style & WS_BORDER) != 0)
        {
            border = 1;
        }

        if ((exStyle & WS_EX_CLIENTEDGE) != 0)
        {
            border += 2;
        }

        if ((exStyle & WS_EX_STATICEDGE) != 0)
        {
            border += 1;
        }

        int top = border + ((style & WS_CAPTION) == WS_CAPTION ? 23 : 0) + (hasMenu ? 20 : 0);
        int right = border + ((style & WS_VSCROLL) != 0 ? 17 : 0);
        int bottom = border + ((style & WS_HSCROLL) != 0 ? 17 : 0);
        return (border, top, right, bottom);
    }

    // ------------------------------------------------------------------ creating and destroying windows

    public static uint CreateWindowCore(
        uint exStyle,
        uint className,
        uint windowName,
        uint style,
        int x,
        int y,
        int width,
        int height,
        uint hParent,
        uint hMenu,
        uint hInstance,
        uint param,
        bool wide,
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
            if (parent == null)
            {
                return Fail(ERROR_INVALID_WINDOW_HANDLE);
            }
        }

        bool child = (style & WS_CHILD) != 0;
        if (child && parent == null)
        {
            return Fail(ERROR_TLW_WITH_WSCHILD);
        }

        uint owner = 0;
        if (!child)
        {
            owner = parent != null ? TopLevelOf(parent).Handle : 0;
            parent = null;
            style |= WS_CLIPSIBLINGS;
            if ((style & WS_POPUP) == 0)
            {
                style |= WS_CAPTION;
            }
        }

        if (x == CW_USEDEFAULT)
        {
            x = child ? 0 : 100 + (26 * (ui.TopLevel.Count % 8));
            y = child ? 0 : 100 + (26 * (ui.TopLevel.Count % 8));
        }

        if (width == CW_USEDEFAULT)
        {
            width = child ? 0 : 1024;
            height = child ? 0 : 768;
        }

        var w = new Window
        {
            Class = cls,
            Style = style & ~WS_VISIBLE,
            ExStyle = exStyle,
            Parent = parent,
            Owner = owner,
            X = x,
            Y = y,
            Width = Math.Max(0, width),
            Height = Math.Max(0, height),
            Instance = hInstance,
            WndProc = cls.WndProc,
            Wide = cls.System ? wide : cls.Wide,
            Extra = new byte[Math.Max(0, cls.WndExtra)],
            Text = ReadText(windowName, wide),
            Id = child ? hMenu : 0,
            Menu = child ? 0 : hMenu,
        };
        if (!child && w.Menu == 0 && cls.MenuName != 0)
        {
            w.Menu = LoadMenuCore(hInstance, cls.MenuName, cls.Wide);
        }

        w.Handle = E.Handles.Add(w);
        if (parent != null)
        {
            parent.Children.Add(w);
        }
        else
        {
            ui.TopLevel.Insert(0, w);
        }

        EnsureSurface(w);
        beforeCreate?.Invoke(w);
        if (ui.FirstWindowTicks < 0)
        {
            ui.FirstWindowTicks = Environment.TickCount64;
        }

        Trace($"CreateWindowEx(\"{cls.Name}\", \"{w.Text}\", style=0x{style:X8}, {x},{y} {width}x{height}) -> 0x{w.Handle:X}");

        // CREATESTRUCT: lpCreateParams, hInstance, hMenu, hwndParent, cy, cx, y, x, style, lpszName, lpszClass, dwExStyle
        uint cs = E.ProcessHeap.Alloc(48, true);
        uint nameCopy = AllocText(w.Text, w.Wide), classCopy = className >> 16 == 0 ? className : AllocText(cls.Name, w.Wide);
        uint[] fields = [param, hInstance, hMenu, hParent, (uint)w.Height, (uint)w.Width, (uint)y, (uint)x, style, nameCopy, classCopy, exStyle];
        for (int i = 0; i < fields.Length; i++)
        {
            M.Write32(cs + ((uint)i * 4), fields[i]);
        }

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
                w.X = (int)M.Read32(cs + 28);
                w.Y = (int)M.Read32(cs + 24);
                w.Width = Math.Max(0, (int)M.Read32(cs + 20));
                w.Height = Math.Max(0, (int)M.Read32(cs + 16));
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
                if (!w.Destroyed)
                {
                    DestroyWindowCore(w);
                }

                return 0;
            }
        }
        finally
        {
            E.ProcessHeap.Free(nameCopy);
            if (classCopy != className)
            {
                E.ProcessHeap.Free(classCopy);
            }

            E.ProcessHeap.Free(cs);
        }

        Send(w, WM_SIZE, 0, (uint)(w.ClientWidth & 0xFFFF) | ((uint)w.ClientHeight << 16));
        Send(w, WM_MOVE, 0, MoveParam(w));
        if (child && (exStyle & WS_EX_NOPARENTNOTIFY) == 0 && parent != null)
        {
            Send(parent, WM_PARENTNOTIFY, WM_CREATE | (w.Id << 16), w.Handle);
        }

        if ((style & WS_VISIBLE) != 0 && !w.Destroyed)
        {
            ShowWindowCore(w, SW_SHOW);
        }

        if ((style & WS_MAXIMIZE) != 0)
        {
            w.Style |= WS_MAXIMIZE;
        }

        return w.Destroyed ? 0 : w.Handle;
    }

    public static void DestroyWindowCore(Window w, bool sendMessages = true)
    {
        if (w.Destroying || w.Destroyed)
        {
            return;
        }

        w.Destroying = true;
        var ui = Ui;
        Trace($"DestroyWindow(0x{w.Handle:X} \"{w.Text}\")");
        w.Style &= ~WS_VISIBLE;
        if (sendMessages && w.IsChildWindow && (w.ExStyle & WS_EX_NOPARENTNOTIFY) == 0)
        {
            Send(w.Parent!, WM_PARENTNOTIFY, WM_DESTROY | (w.Id << 16), w.Handle);
        }

        if (sendMessages && HasHooks(WH_CBT))
        {
            CallHooks(WH_CBT, HCBT_DESTROYWND, w.Handle, 0);
        }

        if (sendMessages)
        {
            Send(w, WM_DESTROY, 0, 0);
        }

        foreach (var c in w.Children.ToArray())
        {
            DestroyWindowCore(c, sendMessages);
        }

        foreach (var o in ui.TopLevel.Where(t => t.Owner == w.Handle).ToArray())
        {
            DestroyWindowCore(o, sendMessages);
        }

        if (sendMessages)
        {
            Send(w, WM_NCDESTROY, 0, 0);
        }

        ui.Timers.RemoveAll(t => t.Hwnd == w.Handle);
        for (var n = ui.Posted.First; n != null;)
        {
            var next = n.Next;
            if (n.Value.Hwnd == w.Handle)
            {
                ui.Posted.Remove(n);
            }

            n = next;
        }

        if (ui.Focus == w.Handle)
        {
            ui.Focus = 0;
        }

        if (ui.Capture == w.Handle)
        {
            ui.Capture = 0;
        }

        if (w.IsChildWindow)
        {
            w.Parent!.Children.Remove(w);
        }
        else
        {
            ui.TopLevel.Remove(w);
        }

        if (ui.Active == w.Handle)
        {
            ui.Active = 0;
            var next = ui.TopLevel.FirstOrDefault(t => t.Visible);
            if (next != null)
            {
                Activate(next);
            }
        }

        foreach (var dc in ui.WindowDcs.Where(kv => kv.Value == w).Select(kv => kv.Key).ToArray())
        {
            ui.WindowDcs.Remove(dc);
            E.Handles.Close(dc);
        }

        w.Destroyed = true;
        E.Handles.Close(w.Handle);
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Converts a client rectangle into the window rectangle for a style.</summary>
    [Export]
    public static bool AdjustWindowRect(uint rect, uint style, bool menu) => AdjustWindowRectEx(rect, style, menu, 0);

    /// <summary>Converts a client rectangle into the window rectangle for a style and extended style.</summary>
    [Export]
    public static bool AdjustWindowRectEx(uint rect, uint style, bool menu, uint exStyle)
    {
        if ((style & (WS_POPUP | WS_CHILD)) == 0)
        {
            style |= WS_CAPTION;
        }

        var (l, t, r, b) = NcInsets(style & ~(WS_VSCROLL | WS_HSCROLL), exStyle, menu);
        var rc = Gdi32.ReadRect(rect);
        Gdi32.WriteRect(rect, new(rc.Left - l, rc.Top - t, rc.Right + r, rc.Bottom + b));
        return true;
    }

    /// <summary>Creates a window: sends WM_NCCREATE, WM_CREATE, WM_SIZE and WM_MOVE, and shows it if WS_VISIBLE is set. The window is not displayed on the Mac; it draws into an off-screen bitmap.</summary>
    [Export]
    public static uint CreateWindowExA(uint exStyle, uint className, uint windowName, uint style, int x, int y, int width, int height, uint parent, uint menu, uint hInstance, uint param) => CreateWindowCore(exStyle, className, windowName, style, x, y, width, height, parent, menu, hInstance, param, false);

    /// <summary>Creates a window: sends WM_NCCREATE, WM_CREATE, WM_SIZE and WM_MOVE, and shows it if WS_VISIBLE is set. The window is not displayed on the Mac; it draws into an off-screen bitmap.</summary>
    [Export]
    public static uint CreateWindowExW(uint exStyle, uint className, uint windowName, uint style, int x, int y, int width, int height, uint parent, uint menu, uint hInstance, uint param) => CreateWindowCore(exStyle, className, windowName, style, x, y, width, height, parent, menu, hInstance, param, true);

    /// <summary>Destroys a window, its children and owned windows (WM_DESTROY, WM_NCDESTROY).</summary>
    [Export]
    public static bool DestroyWindow(uint hwnd)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        DestroyWindowCore(w);
        return true;
    }

    // ------------------------------------------------------------------ private helpers

    private static uint MoveParam(Window w)
    {
        var (cx, cy) = ClientOrigin(w);
        if (w.IsChildWindow)
        {
            var (px, py) = ClientOrigin(w.Parent!);
            cx -= px;
            cy -= py;
        }

        return (uint)(cx & 0xFFFF) | ((uint)(cy & 0xFFFF) << 16);
    }
}
