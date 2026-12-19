using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>
/// user32.dll: keyboard and mouse events of the host window become window messages,
/// key states (GetAsyncKeyState, GetKeyState) and the cursor position.
/// </content>
public static partial class User32
{
    public const uint WM_CAPTURECHANGED = 0x215;
    public const uint WM_MOUSEMOVE = 0x200;
    public const uint WM_LBUTTONDOWN = 0x201;
    public const uint WM_LBUTTONUP = 0x202;
    public const uint WM_LBUTTONDBLCLK = 0x203;
    public const uint WM_RBUTTONDOWN = 0x204;
    public const uint WM_RBUTTONUP = 0x205;
    public const uint WM_RBUTTONDBLCLK = 0x206;
    public const uint WM_MBUTTONDOWN = 0x207;
    public const uint WM_MBUTTONUP = 0x208;
    public const uint WM_MBUTTONDBLCLK = 0x209;
    public const uint WM_MOUSEWHEEL = 0x20A;
    public const uint WM_SYSDEADCHAR = 0x107;
    public const uint CS_DBLCLKS = 0x8;

    private static (int button, long time, int x, int y) lastClick = (-1, 0, 0, 0);
    private static bool pumping;

    private static readonly bool InputLog = Environment.GetEnvironmentVariable("SHARP86_INPUTLOG") == "1";

    /// <summary>Turns the host's input events into window messages (called from the message functions).</summary>
    public static void PumpInput()
    {
        var display = E.Host.Display;
        if (pumping || !display.Available || !display.HasInput)
        {
            return;
        }

        pumping = true;
        try
        {
            while (display.TryGetInput(out var e))
            {
                HandleInput(e);
            }
        }
        finally
        {
            pumping = false;
        }
    }

    private static uint MouseKeys() =>
        (IsDown(VK_LBUTTON) ? 1u : 0) | (IsDown(VK_RBUTTON) ? 2u : 0) | (IsDown(VK_SHIFT) ? 4u : 0) |
        (IsDown(VK_CONTROL) ? 8u : 0) | (IsDown(VK_MBUTTON) ? 0x10u : 0);

    /// <summary>
    /// The deepest visible window at a screen position (the mouse capture wins). Like Windows, a window whose
    /// WM_NCHITTEST answers HTTRANSPARENT (group boxes, plain static controls) lets the point through to the next
    /// sibling below it, or to its parent.
    /// </summary>
    public static Window? HitTest(int x, int y, bool capture = true)
    {
        if (capture && Win(Ui.Capture) is { } cap)
        {
            return cap;
        }

        foreach (var t in Ui.TopLevel)
        {
            if (!t.Visible)
            {
                continue;
            }

            var (tx, ty) = WindowOrigin(t);
            if (x < tx || y < ty || x >= tx + t.Width || y >= ty + t.Height)
            {
                continue;
            }

            return HitChild(t, x, y);
        }

        return null;
    }

    private static Window HitChild(Window parent, int x, int y)
    {
        uint lp = (uint)(x & 0xFFFF) | ((uint)(y & 0xFFFF) << 16);
        foreach (var c in parent.Children.ToArray())
        {
            if (!c.Visible)
            {
                continue;
            }

            var (cx, cy) = WindowOrigin(c);
            if (x < cx || y < cy || x >= cx + c.Width || y >= cy + c.Height)
            {
                continue;
            }

            if (Send(c, WM_NCHITTEST, 0, lp) == HTTRANSPARENT)
            {
                continue;
            }

            return HitChild(c, x, y);
        }

        return parent;
    }

    private static uint ClientParam(Window w, int sx, int sy)
    {
        var (cx, cy) = ClientOrigin(w);
        return (uint)((sx - cx) & 0xFFFF) | ((uint)((sy - cy) & 0xFFFF) << 16);
    }

    private static Window? KeyTarget() => Win(Ui.Focus) ?? Win(Ui.Active) ?? MainWindow();

    private static void PostInput(Window w, uint msg, uint wp, uint lp)
    {
        var ui = Ui;
        if (msg == WM_MOUSEMOVE)
        {
            for (var n = ui.Posted.First; n != null; n = n.Next)
            {
                if (n.Value.Message == WM_MOUSEMOVE && n.Value.Hwnd == w.Handle)
                {
                    ui.Posted.Remove(n);
                    break;
                }
            }
        }

        ui.Posted.AddLast(new Msg(w.Handle, msg, wp, lp, E.TickCount, ui.CursorX, ui.CursorY));
        if (InputLog)
        {
            E.Log($"sharp86: input 0x{msg:X4} -> hwnd 0x{w.Handle:X} \"{w.Class.Name}\" wp=0x{wp:X} lp=0x{lp:X}");
        }
    }

    /// <summary>
    /// Like Windows after a capture change (and other changes under the cursor): queues a synthetic WM_MOUSEMOVE at the
    /// current cursor position for the window that now gets the mouse.
    /// </summary>
    public static void QueueMouseMove()
    {
        if (!InteractiveDisplay)
        {
            return;
        }

        var ui = Ui;
        var w = HitTest(ui.CursorX, ui.CursorY);
        if (w != null)
        {
            PostInput(w, WM_MOUSEMOVE, MouseKeys(), ClientParam(w, ui.CursorX, ui.CursorY));
        }
    }

    private static void HandleInput(InputEvent e)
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
                    if (generic != vk)
                    {
                        SetKey(generic, down || IsDown(vk == 0xA0 ? 0xA1 : vk == 0xA1 ? 0xA0 : vk == 0xA2 ? 0xA3 : vk == 0xA3 ? 0xA2 : vk == 0xA4 ? 0xA5 : 0xA4));
                    }

                    var target = KeyTarget();
                    if (target == null)
                    {
                        return;
                    }

                    int scan = ScanCode(vk);
                    uint lp = 1u | ((uint)(scan & 0xFF) << 16) | ((scan & 0x100) != 0 ? 1u << 24 : 0) | (wasDown ? 1u << 30 : 0) | (down ? 0 : 1u << 31);
                    bool sys = IsDown(VK_MENU) || generic == VK_F10 || (!down && generic == VK_MENU);
                    if (sys)
                    {
                        lp |= 1u << 29;
                    }

                    PostInput(target, down ? (sys ? WM_SYSKEYDOWN : WM_KEYDOWN) : (sys ? WM_SYSKEYUP : WM_KEYUP), (uint)generic, lp);
                    return;
                }

            case InputKind.Char:
                {
                    var target = KeyTarget();
                    if (target == null)
                    {
                        return;
                    }

                    uint ch = target.Wide ? e.Char : e.Char < 0x100 ? e.Char : '?';
                    PostInput(target, IsDown(VK_MENU) ? WM_SYSCHAR : WM_CHAR, ch, 1);
                    return;
                }

            case InputKind.MouseMove or InputKind.MouseDown or InputKind.MouseUp or InputKind.Wheel:
                {
                    int sx, sy;
                    if (!relativeMouse)
                    {
                        sx = frameX + e.X;
                        sy = frameY + e.Y;
                    }
                    else
                    {
                        sx = Math.Clamp(ui.CursorX + e.DX, 0, ScreenWidth - 1);
                        sy = Math.Clamp(ui.CursorY + e.DY, 0, ScreenHeight - 1);
                    }

                    ui.CursorX = sx;
                    ui.CursorY = sy;
                    int button = Math.Clamp(e.Code, 0, 2);
                    int vkButton = button switch { 0 => VK_LBUTTON, 1 => VK_RBUTTON, _ => VK_MBUTTON };
                    if (e.Kind == InputKind.MouseDown)
                    {
                        SetKey(vkButton, true);
                    }

                    if (e.Kind == InputKind.MouseUp)
                    {
                        SetKey(vkButton, false);
                    }

                    if (e.Kind == InputKind.Wheel)
                    {
                        var wt = Win(ui.Focus) ?? HitTest(sx, sy);
                        if (wt != null)
                        {
                            PostInput(wt, WM_MOUSEWHEEL, ((uint)(e.Code & 0xFFFF) << 16) | MouseKeys(), (uint)(sx & 0xFFFF) | ((uint)(sy & 0xFFFF) << 16));
                        }

                        return;
                    }

                    var w = HitTest(sx, sy);
                    if (w == null)
                    {
                        return;
                    }

                    uint lp = ClientParam(w, sx, sy);
                    if (e.Kind == InputKind.MouseMove)
                    {
                        PostInput(w, WM_MOUSEMOVE, MouseKeys(), lp);
                        return;
                    }

                    if (e.Kind == InputKind.MouseDown)
                    {
                        var top = TopLevelOf(w);
                        if (ui.Active != top.Handle && (top.Style & WS_DISABLED) == 0)
                        {
                            Activate(top);
                        }

                        if (w.IsChildWindow && (w.Style & WS_DISABLED) == 0 &&
                            ((w.Class.System && w.Class.Name.ToUpperInvariant() is "EDIT" or "BUTTON" or "LISTBOX" or "COMBOBOX") || (w.Style & 0x10000) != 0))
                        {
                            SetFocusCore(w.Handle);
                        }

                        long now = Environment.TickCount64;
                        bool dbl = (w.Class.Style & CS_DBLCLKS) != 0 && lastClick.button == button && now - lastClick.time < 500 &&
                                   Math.Abs(lastClick.x - sx) <= 4 && Math.Abs(lastClick.y - sy) <= 4;
                        lastClick = dbl ? (-1, 0, 0, 0) : (button, now, sx, sy);
                        uint msg = button switch { 0 => dbl ? WM_LBUTTONDBLCLK : WM_LBUTTONDOWN, 1 => dbl ? WM_RBUTTONDBLCLK : WM_RBUTTONDOWN, _ => dbl ? WM_MBUTTONDBLCLK : WM_MBUTTONDOWN };
                        PostInput(w, msg, MouseKeys(), lp);
                    }
                    else
                    {
                        PostInput(w, button switch { 0 => WM_LBUTTONUP, 1 => WM_RBUTTONUP, _ => WM_MBUTTONUP }, MouseKeys(), lp);
                    }

                    return;
                }

            case InputKind.Close:
                {
                    var main = MainWindow();
                    if (main == null)
                    {
                        E.Log("sharp86: window closed.");
                        throw new ProcessExitException(0);
                    }

                    Trace("host window closed -> WM_CLOSE");
                    Post(main.Handle, WM_SYSCOMMAND, SC_CLOSE, 0);
                    ui.CloseAfterDone = true;
                    ui.CloseAfterAt = Environment.TickCount64;
                    return;
                }
        }
    }
}
