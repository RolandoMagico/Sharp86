using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>
/// Connection between the window manager and the host display: the visible windows are composed into one frame
/// (like the screen would show them) and presented at up to 60 frames per second; keyboard and mouse events of the
/// host window become window messages, key states (GetAsyncKeyState, GetKeyState) and the cursor position.
/// </summary>
public static partial class User32Shared
{
    // ------------------------------------------------------------------ composing the screen

    static G.GdiBitmap? _canvas;
    static uint _canvasDc;

    /// <summary>The window the frame is built around: the first visible top-level window without owner.</summary>
    public static Window? MainWindow() =>
        Ui.TopLevel.FirstOrDefault(t => t.Visible && t.Owner == 0) ?? Ui.TopLevel.FirstOrDefault(t => t.Visible);

    /// <summary>
    /// Composes what the screen shows in the area of the main window: all visible top-level windows that overlap it,
    /// bottom to top (so dialogs appear over their owner), each with frame, caption, menu bar, client area and children.
    /// Returns the frame and the screen position of its top-left pixel.
    /// </summary>
    public static (G.GdiBitmap frame, int x, int y, string title)? ComposeScreen()
    {
        var main = MainWindow();
        if (main == null) return null;
        RaiseBeforeScreenshot(); // e.g. DirectDraw copies its primary surface into the window
        var (mx, my) = WindowOrigin(main);
        int W = Math.Max(1, main.Width), H = Math.Max(1, main.Height);
        if (_canvas == null || _canvas.Width != W || _canvas.Height != H)
        {
            if (_canvasDc != 0) { E.Handles.Close(_canvasDc); _canvasDc = 0; }
            if (_canvas != null) E.Handles.Close(_canvas.Handle);
            _canvas = new G.GdiBitmap { Width = W, Height = H, BitsPerPixel = 32, IsStock = true };
            _canvas.Handle = E.Handles.Add(_canvas);
            var dc = new G.GdiDc();
            G.State.InitDcDefaults(dc, _canvas);
            dc.Handle = _canvasDc = E.Handles.Add(dc);
        }
        // a DirectDraw fullscreen window covers the whole frame; otherwise start with a black screen
        if (!main.ExclusiveFullscreen || main.Insets.l != 0 || main.Insets.t != 0) Array.Fill(_canvas.EnsurePixels(), 0xFF000000u);
        else _canvas.EnsurePixels();
        foreach (var t in Enumerable.Reverse(Ui.TopLevel).ToArray())
        {
            if (!t.Visible) continue;
            var (tx, ty) = WindowOrigin(t);
            if (tx >= mx + W || ty >= my + H || tx + t.Width <= mx || ty + t.Height <= my) continue;
            DrawWindowFrame(t, tx - mx, ty - my);
        }
        return (_canvas, mx, my, main.Text);
    }

    /// <summary>Draws a top-level window (non-client area and contents) into the canvas at (x, y).</summary>
    static void DrawWindowFrame(Window w, int x, int y)
    {
        var dc = G.GetDc(_canvasDc)!;
        var ins = w.Insets;
        bool caption = (w.Style & WS_CAPTION) == WS_CAPTION;
        if (ins.l > 0 || ins.t > 0)
        {
            FillColor(_canvasDc, new(x, y, x + w.Width, y + w.Height), COLOR_ACTIVEBORDER);
            if (caption)
            {
                bool active = Ui.Active == w.Handle;
                FillColor(_canvasDc, new(x, y, x + w.Width, y + ins.l + 23), active ? COLOR_ACTIVECAPTION : 3);
                dc.S.BkMode = G.TRANSPARENT;
                dc.S.TextColor = SysColors[COLOR_CAPTIONTEXT];
                G.DrawExtTextOut(dc, x + ins.l + 6, y + ins.l + 3, 0, 0, w.Text, 0);
            }
            if (w.Menu != 0 && !w.IsChildWindow && E.Handles.Get(w.Menu) is MenuObject menu)
            {
                int top = y + ins.t - 20;
                FillColor(_canvasDc, new(x + ins.l, top, x + w.Width - ins.r, y + ins.t), COLOR_MENU);
                dc.S.BkMode = G.TRANSPARENT;
                dc.S.TextColor = 0;
                int mx = x + ins.l + 8;
                foreach (var item in menu.Items.Where(i => !i.Separator))
                {
                    string t = StripPrefix(item.Text);
                    G.DrawExtTextOut(dc, mx, top + 2, 0, 0, t, 0);
                    mx += G.MeasureText(dc, t).cx + 16;
                }
            }
        }
        CopySurface(w, x + ins.l, y + ins.t);
    }

    /// <summary>Copies a window's client surface (and, unless DirectDraw covers them, its children) row by row.</summary>
    static void CopySurface(Window w, int ox, int oy)
    {
        var canvas = _canvas!;
        var dst = canvas.Pixels!;
        var src = w.Surface;
        var px = src.EnsurePixels();
        int x0 = Math.Max(0, -ox), x1 = Math.Min(src.Width, canvas.Width - ox);
        if (x1 > x0)
            for (int y = Math.Max(0, -oy); y < src.Height && oy + y < canvas.Height; y++)
                Array.Copy(px, y * src.Width + x0, dst, (oy + y) * canvas.Width + ox + x0, x1 - x0);
        if (w.ExclusiveFullscreen) return; // DirectDraw's fullscreen picture covers the child windows
        foreach (var c in Enumerable.Reverse(w.Children))
        {
            if (!c.Visible) continue;
            var ci = c.Insets;
            if (ci.l > 0 || ci.t > 0)
                FillRectCore(_canvasDc, new(ox + c.X, oy + c.Y, ox + c.X + c.Width, oy + c.Y + c.Height), SysColorBrush(COLOR_BTNSHADOW));
            CopySurface(c, ox + c.X + ci.l, oy + c.Y + ci.t);
        }
    }

    // ------------------------------------------------------------------ presenting

    static long _lastPresent;
    static int _frameX, _frameY;

    /// <summary>Presents the screen to the host window (at most every 16 ms unless forced).</summary>
    public static void PumpDisplay(bool force = false)
    {
        var display = E.Host.Display;
        if (!display.Available) return;
        long now = Environment.TickCount64;
        if (!force && now - _lastPresent < 16) return;
        _lastPresent = now;
        var frame = ComposeScreen();
        if (frame == null) return;
        var (bmp, x, y, title) = frame.Value;
        _frameX = x;
        _frameY = y;
        display.Present(bmp.Pixels, bmp.Width, bmp.Height, title);
        bool fullscreen = MainWindow()?.ExclusiveFullscreen == true;
        if (fullscreen != _fullscreen) { _fullscreen = fullscreen; display.SetFullscreen(fullscreen); }
    }

    static bool _fullscreen, _relativeMouse;

    /// <summary>
    /// Relative mouse mode: a program that hides the cursor and moves it with SetCursorPos (to steer by mouse
    /// movement) gets the host's movements added to the cursor position instead of absolute positions.
    /// </summary>
    public static void UpdateMouseMode()
    {
        var ui = Ui;
        if (ui.CursorShow >= 0) ui.CursorWarped = false;
        bool relative = ui.CursorShow < 0 && ui.CursorWarped;
        if (relative == _relativeMouse) return;
        _relativeMouse = relative;
        Trace($"relative mouse mode {(relative ? "on" : "off")}");
        E.Host.Display.SetRelativeMouse(relative);
    }

    /// <summary>True while a host window can deliver input, so waiting for messages is not "idle forever".</summary>
    public static bool InteractiveDisplay => E.Host.Display.Available;

    // ------------------------------------------------------------------ keyboard state

    /// <summary>Key states as in GetKeyboardState: bit 0x80 = down, bit 0x01 = toggled.</summary>
    public static readonly byte[] KeyStates = new byte[256];
    static readonly bool[] _pressedSinceQuery = new bool[256];

    public const int VK_LBUTTON = 1, VK_RBUTTON = 2, VK_MBUTTON = 4, VK_BACK = 8, VK_TAB = 9, VK_RETURN = 13, VK_SHIFT = 16,
        VK_CONTROL = 17, VK_MENU = 18, VK_CAPITAL = 20, VK_ESCAPE = 27, VK_F4 = 115, VK_F10 = 121, VK_NUMLOCK = 144, VK_SCROLL = 145;

    public static bool IsDown(int vk) => (KeyStates[vk & 0xFF] & 0x80) != 0;

    public static int AsyncKeyState(int vk)
    {
        PumpInput();
        vk &= 0xFF;
        int r = (IsDown(vk) ? 0x8000 : 0) | (_pressedSinceQuery[vk] ? 1 : 0);
        _pressedSinceQuery[vk] = false;
        return (short)r;
    }

    public static int KeyStateOf(int vk) => (short)((IsDown(vk) ? 0x8000 : 0) | (KeyStates[vk & 0xFF] & 1));

    static void SetKey(int vk, bool down)
    {
        vk &= 0xFF;
        if (down && !IsDown(vk))
        {
            _pressedSinceQuery[vk] = true;
            if (vk is VK_CAPITAL or VK_NUMLOCK or VK_SCROLL) KeyStates[vk] ^= 1;
        }
        KeyStates[vk] = (byte)((KeyStates[vk] & 1) | (down ? 0x80 : 0));
    }

    /// <summary>Set-1 scan codes of the common keys (US layout); bit 0x100 marks extended keys.</summary>
    public static int ScanCode(int vk) => vk switch
    {
        VK_ESCAPE => 0x01, >= '1' and <= '9' => 0x02 + vk - '1', '0' => 0x0B, 0xBD => 0x0C, 0xBB => 0x0D, VK_BACK => 0x0E,
        VK_TAB => 0x0F, 'Q' => 0x10, 'W' => 0x11, 'E' => 0x12, 'R' => 0x13, 'T' => 0x14, 'Y' => 0x15, 'U' => 0x16, 'I' => 0x17,
        'O' => 0x18, 'P' => 0x19, 0xDB => 0x1A, 0xDD => 0x1B, VK_RETURN => 0x1C, VK_CONTROL or 0xA2 => 0x1D, 'A' => 0x1E,
        'S' => 0x1F, 'D' => 0x20, 'F' => 0x21, 'G' => 0x22, 'H' => 0x23, 'J' => 0x24, 'K' => 0x25, 'L' => 0x26, 0xBA => 0x27,
        0xDE => 0x28, 0xC0 => 0x29, VK_SHIFT or 0xA0 => 0x2A, 0xDC => 0x2B, 'Z' => 0x2C, 'X' => 0x2D, 'C' => 0x2E, 'V' => 0x2F,
        'B' => 0x30, 'N' => 0x31, 'M' => 0x32, 0xBC => 0x33, 0xBE => 0x34, 0xBF => 0x35, 0xA1 => 0x36, 0x6A => 0x37,
        VK_MENU or 0xA4 => 0x38, ' ' => 0x39, VK_CAPITAL => 0x3A, >= 0x70 and <= 0x79 => 0x3B + vk - 0x70, VK_NUMLOCK => 0x145,
        VK_SCROLL => 0x46, 0x24 => 0x147, 0x26 => 0x148, 0x21 => 0x149, 0x6D => 0x4A, 0x25 => 0x14B, 0x27 => 0x14D,
        0x6B => 0x4E, 0x23 => 0x14F, 0x28 => 0x150, 0x22 => 0x151, 0x2D => 0x152, 0x2E => 0x153, 0x7A => 0x57, 0x7B => 0x58,
        0xA3 => 0x11D, 0xA5 => 0x138, >= 0x60 and <= 0x69 => new[] { 0x52, 0x4F, 0x50, 0x51, 0x4B, 0x4C, 0x4D, 0x47, 0x48, 0x49 }[vk - 0x60],
        _ => 0,
    };

    // ------------------------------------------------------------------ input -> messages

    public const uint WM_CAPTURECHANGED = 0x215, WM_MOUSEMOVE = 0x200, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_LBUTTONDBLCLK = 0x203,
        WM_RBUTTONDOWN = 0x204, WM_RBUTTONUP = 0x205, WM_RBUTTONDBLCLK = 0x206, WM_MBUTTONDOWN = 0x207, WM_MBUTTONUP = 0x208,
        WM_MBUTTONDBLCLK = 0x209, WM_MOUSEWHEEL = 0x20A, WM_SYSDEADCHAR = 0x107;
    public const uint CS_DBLCLKS = 0x8;

    static (int button, long time, int x, int y) _lastClick = (-1, 0, 0, 0);
    static bool _pumping;

    /// <summary>Turns the host's input events into window messages (called from the message functions).</summary>
    public static void PumpInput()
    {
        var display = E.Host.Display;
        if (_pumping || !display.Available || !display.HasInput) return;
        _pumping = true;
        try { while (display.TryGetInput(out var e)) HandleInput(e); }
        finally { _pumping = false; }
    }

    static uint MouseKeys() =>
        (IsDown(VK_LBUTTON) ? 1u : 0) | (IsDown(VK_RBUTTON) ? 2u : 0) | (IsDown(VK_SHIFT) ? 4u : 0) |
        (IsDown(VK_CONTROL) ? 8u : 0) | (IsDown(VK_MBUTTON) ? 0x10u : 0);

    /// <summary>
    /// The deepest visible window at a screen position (the mouse capture wins). Like Windows, a window whose
    /// WM_NCHITTEST answers HTTRANSPARENT (group boxes, plain static controls) lets the point through to the next
    /// sibling below it, or to its parent.
    /// </summary>
    public static Window? HitTest(int x, int y, bool capture = true)
    {
        if (capture && Win(Ui.Capture) is { } cap) return cap;
        foreach (var t in Ui.TopLevel)
        {
            if (!t.Visible) continue;
            var (tx, ty) = WindowOrigin(t);
            if (x < tx || y < ty || x >= tx + t.Width || y >= ty + t.Height) continue;
            return HitChild(t, x, y);
        }
        return null;
    }

    static Window HitChild(Window parent, int x, int y)
    {
        uint lp = (uint)(x & 0xFFFF) | ((uint)(y & 0xFFFF) << 16);
        foreach (var c in parent.Children.ToArray())
        {
            if (!c.Visible) continue;
            var (cx, cy) = WindowOrigin(c);
            if (x < cx || y < cy || x >= cx + c.Width || y >= cy + c.Height) continue;
            if (Send(c, WM_NCHITTEST, 0, lp) == HTTRANSPARENT) continue;
            return HitChild(c, x, y);
        }
        return parent;
    }

    static uint ClientParam(Window w, int sx, int sy)
    {
        var (cx, cy) = ClientOrigin(w);
        return (uint)((sx - cx) & 0xFFFF) | ((uint)((sy - cy) & 0xFFFF) << 16);
    }

    static Window? KeyTarget() => Win(Ui.Focus) ?? Win(Ui.Active) ?? MainWindow();

    static void PostInput(Window w, uint msg, uint wp, uint lp)
    {
        var ui = Ui;
        if (msg == WM_MOUSEMOVE)
            for (var n = ui.Posted.First; n != null; n = n.Next)
                if (n.Value.Message == WM_MOUSEMOVE && n.Value.Hwnd == w.Handle) { ui.Posted.Remove(n); break; }
        ui.Posted.AddLast(new Msg(w.Handle, msg, wp, lp, E.TickCount, ui.CursorX, ui.CursorY));
        if (InputLog) E.Log($"sharp86: input 0x{msg:X4} -> hwnd 0x{w.Handle:X} \"{w.Class.Name}\" wp=0x{wp:X} lp=0x{lp:X}");
    }

    static readonly bool InputLog = Environment.GetEnvironmentVariable("SHARP86_INPUTLOG") == "1";

    /// <summary>
    /// Like Windows after a capture change (and other changes under the cursor): queues a synthetic WM_MOUSEMOVE at the
    /// current cursor position for the window that now gets the mouse.
    /// </summary>
    public static void QueueMouseMove()
    {
        if (!InteractiveDisplay) return;
        var ui = Ui;
        var w = HitTest(ui.CursorX, ui.CursorY);
        if (w != null) PostInput(w, WM_MOUSEMOVE, MouseKeys(), ClientParam(w, ui.CursorX, ui.CursorY));
    }

    static void HandleInput(InputEvent e)
    {
        var ui = Ui;
        switch (e.Kind)
        {
            case InputKind.KeyDown or InputKind.KeyUp:
            {
                bool down = e.Kind == InputKind.KeyDown;
                int vk = e.Code & 0xFF;
                int generic = vk switch { 0xA0 or 0xA1 => VK_SHIFT, 0xA2 or 0xA3 => VK_CONTROL, 0xA4 or 0xA5 => VK_MENU, _ => vk };
                bool wasDown = IsDown(generic);
                SetKey(vk, down);
                if (generic != vk) SetKey(generic, down || IsDown(vk == 0xA0 ? 0xA1 : vk == 0xA1 ? 0xA0 : vk == 0xA2 ? 0xA3 : vk == 0xA3 ? 0xA2 : vk == 0xA4 ? 0xA5 : 0xA4));
                var target = KeyTarget();
                if (target == null) return;
                int scan = ScanCode(vk);
                uint lp = 1u | ((uint)(scan & 0xFF) << 16) | ((scan & 0x100) != 0 ? 1u << 24 : 0) | (wasDown ? 1u << 30 : 0) | (down ? 0 : 1u << 31);
                bool sys = IsDown(VK_MENU) || generic == VK_F10 || (!down && generic == VK_MENU);
                if (sys) lp |= 1u << 29;
                PostInput(target, down ? (sys ? WM_SYSKEYDOWN : WM_KEYDOWN) : (sys ? WM_SYSKEYUP : WM_KEYUP), (uint)generic, lp);
                return;
            }
            case InputKind.Char:
            {
                var target = KeyTarget();
                if (target == null) return;
                uint ch = target.Wide ? e.Char : e.Char < 0x100 ? e.Char : '?';
                PostInput(target, IsDown(VK_MENU) ? WM_SYSCHAR : WM_CHAR, ch, 1);
                return;
            }
            case InputKind.MouseMove or InputKind.MouseDown or InputKind.MouseUp or InputKind.Wheel:
            {
                int sx, sy;
                if (!_relativeMouse) { sx = _frameX + e.X; sy = _frameY + e.Y; }
                else
                {
                    sx = Math.Clamp(ui.CursorX + e.DX, 0, ScreenWidth - 1);
                    sy = Math.Clamp(ui.CursorY + e.DY, 0, ScreenHeight - 1);
                }
                ui.CursorX = sx;
                ui.CursorY = sy;
                int button = Math.Clamp(e.Code, 0, 2);
                int vkButton = button switch { 0 => VK_LBUTTON, 1 => VK_RBUTTON, _ => VK_MBUTTON };
                if (e.Kind == InputKind.MouseDown) SetKey(vkButton, true);
                if (e.Kind == InputKind.MouseUp) SetKey(vkButton, false);
                if (e.Kind == InputKind.Wheel)
                {
                    var wt = Win(ui.Focus) ?? HitTest(sx, sy);
                    if (wt != null) PostInput(wt, WM_MOUSEWHEEL, ((uint)(e.Code & 0xFFFF) << 16) | MouseKeys(), (uint)(sx & 0xFFFF) | ((uint)(sy & 0xFFFF) << 16));
                    return;
                }
                var w = HitTest(sx, sy);
                if (w == null) return;
                uint lp = ClientParam(w, sx, sy);
                if (e.Kind == InputKind.MouseMove) { PostInput(w, WM_MOUSEMOVE, MouseKeys(), lp); return; }
                if (e.Kind == InputKind.MouseDown)
                {
                    var top = TopLevelOf(w);
                    if (ui.Active != top.Handle && (top.Style & WS_DISABLED) == 0) Activate(top);
                    if (w.IsChildWindow && (w.Style & WS_DISABLED) == 0 &&
                        (w.Class.System && w.Class.Name.ToUpperInvariant() is "EDIT" or "BUTTON" or "LISTBOX" or "COMBOBOX" || (w.Style & 0x10000) != 0))
                        SetFocusCore(w.Handle);
                    long now = Environment.TickCount64;
                    bool dbl = (w.Class.Style & CS_DBLCLKS) != 0 && _lastClick.button == button && now - _lastClick.time < 500 &&
                               Math.Abs(_lastClick.x - sx) <= 4 && Math.Abs(_lastClick.y - sy) <= 4;
                    _lastClick = dbl ? (-1, 0, 0, 0) : (button, now, sx, sy);
                    uint msg = button switch { 0 => dbl ? WM_LBUTTONDBLCLK : WM_LBUTTONDOWN, 1 => dbl ? WM_RBUTTONDBLCLK : WM_RBUTTONDOWN, _ => dbl ? WM_MBUTTONDBLCLK : WM_MBUTTONDOWN };
                    PostInput(w, msg, MouseKeys(), lp);
                }
                else PostInput(w, button switch { 0 => WM_LBUTTONUP, 1 => WM_RBUTTONUP, _ => WM_MBUTTONUP }, MouseKeys(), lp);
                return;
            }
            case InputKind.Close:
            {
                var main = MainWindow();
                if (main == null) { E.Log("sharp86: window closed."); throw new ProcessExitException(0); }
                Trace("host window closed -> WM_CLOSE");
                Post(main.Handle, WM_SYSCOMMAND, SC_CLOSE, 0);
                ui.CloseAfterDone = true;
                ui.CloseAfterAt = Environment.TickCount64;
                return;
            }
        }
    }
}
