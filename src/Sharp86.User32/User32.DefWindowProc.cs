using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>user32.dll: default window procedure.</summary>
public static partial class User32
{
    public const uint SC_CLOSE = 0xF060;
    public const uint HTCLIENT = 1;
    public const uint HTTRANSPARENT = 0xFFFFFFFF;
    public const uint MA_ACTIVATE = 1;

    public static uint DefWindowProcCore(uint hwnd, uint msg, uint wp, uint lp, bool wide)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return 0;
        }

        switch (msg)
        {
            case WM_NCCREATE:
                {
                    uint name = M.Read32(lp + 36);
                    if (name != 0 && (name >> 16) != 0)
                    {
                        w.Text = ReadText(name, wide);
                    }

                    return 1;
                }

            case WM_CLOSE:
                DestroyWindowCore(w);
                return 0;
            case WM_SETTEXT:
                w.Text = ReadText(lp, wide);
                if (!w.IsChildWindow)
                {
                    Trace($"window 0x{w.Handle:X} title: \"{w.Text}\"");
                }

                Invalidate(w, null, true);
                return 1;
            case WM_GETTEXT:
                return (uint)WriteText(lp, w.Text, wp, wide);
            case WM_GETTEXTLENGTH:
                return (uint)w.Text.Length;
            case WM_ERASEBKGND:
                {
                    uint brush = w.Class.Background;
                    if (brush == 0)
                    {
                        return 0;
                    }

                    FillRectCore(wp, ClientRect(w), brush);
                    return 1;
                }

            case WM_PAINT:
                {
                    uint ps = E.ProcessHeap.Alloc(64, true);
                    BeginPaintCore(w, ps);
                    ReleaseDcCore(M.Read32(ps));
                    E.ProcessHeap.Free(ps);
                    return 0;
                }

            case WM_WINDOWPOSCHANGED:
                {
                    uint flags = M.Read32(lp + 24);
                    if ((flags & SWP_NOMOVE) == 0)
                    {
                        Send(w, WM_MOVE, 0, MoveParam(w));
                    }

                    if ((flags & SWP_NOSIZE) == 0)
                    {
                        uint type = (w.Style & WS_MAXIMIZE) != 0 ? 2u : (w.Style & WS_MINIMIZE) != 0 ? 1u : 0u;
                        Send(w, WM_SIZE, type, (uint)(w.ClientWidth & 0xFFFF) | ((uint)w.ClientHeight << 16));
                    }

                    return 0;
                }

            case WM_SYSCOMMAND:
                if ((wp & 0xFFF0) == SC_CLOSE)
                {
                    Send(w, WM_CLOSE, 0, 0);
                }

                return 0;
            case WM_SYSKEYDOWN:
                if (wp == VK_F4 && !w.IsChildWindow)
                {
                    Send(w, WM_SYSCOMMAND, SC_CLOSE, 0); // Alt+F4
                }

                return 0;
            case WM_ACTIVATE:
                if ((wp & 0xFFFF) != 0 && !w.IsChildWindow)
                {
                    SetFocusCore(hwnd);
                }

                return 0;
            case WM_NCHITTEST: return HTCLIENT;
            case WM_MOUSEACTIVATE: return MA_ACTIVATE;
            case WM_NCACTIVATE: return 1;
            case WM_QUERYENDSESSION or WM_QUERYOPEN: return 1;
            case WM_SETFONT:
                w.Font = wp;
                if (lp != 0)
                {
                    Invalidate(w, null, true);
                }

                return 0;
            case WM_GETFONT: return w.Font;
            case WM_SETICON:
                {
                    uint old = wp == 0 ? w.IconSm : w.Icon;
                    if (wp == 0)
                    {
                        w.IconSm = lp;
                    }
                    else
                    {
                        w.Icon = lp;
                    }

                    return old;
                }

            case WM_GETICON: return wp == 0 ? w.IconSm : w.Icon;
            case WM_NOTIFYFORMAT: return wide ? 2u : 1u;
            case >= WM_CTLCOLORMSGBOX and <= WM_CTLCOLORSTATIC:
                {
                    var dc = Gdi32.GetDc(wp);
                    bool white = msg is WM_CTLCOLOREDIT or WM_CTLCOLORLISTBOX;
                    if (dc != null)
                    {
                        dc.S.TextColor = SysColors[COLOR_WINDOWTEXT];
                        dc.S.BkColor = SysColors[white ? COLOR_WINDOW : COLOR_BTNFACE];
                    }

                    return SysColorBrush(white ? COLOR_WINDOW : COLOR_BTNFACE);
                }

            default:
                return 0;
        }
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Default processing of window messages.</summary>
    [Export]
    public static uint DefWindowProcA(uint hwnd, uint msg, uint wp, uint lp) => DefWindowProcCore(hwnd, msg, wp, lp, false);

    /// <summary>Default processing of window messages.</summary>
    [Export]
    public static uint DefWindowProcW(uint hwnd, uint msg, uint wp, uint lp) => DefWindowProcCore(hwnd, msg, wp, lp, true);
}
