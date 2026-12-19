using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>
/// user32.dll: the system window classes BUTTON, STATIC, EDIT, LISTBOX and COMBOBOX: enough state and painting
/// for programs that create and query standard controls (no keyboard or mouse input in a headless run).
/// </summary>
public static partial class User32
{
    public const uint BM_GETCHECK = 0xF0, BM_SETCHECK = 0xF1, BM_GETSTATE = 0xF2, BM_SETSTATE = 0xF3, BM_CLICK = 0xF5;
    public const uint EM_GETSEL = 0xB0, EM_SETSEL = 0xB1, EM_GETMODIFY = 0xB8, EM_SETMODIFY = 0xB9, EM_GETLINECOUNT = 0xBA,
        EM_REPLACESEL = 0xC2, EM_LIMITTEXT = 0xC5, EM_SETREADONLY = 0xCF, EM_GETLIMITTEXT = 0xD5;
    public const uint LB_ADDSTRING = 0x180, LB_INSERTSTRING = 0x181, LB_DELETESTRING = 0x182, LB_RESETCONTENT = 0x184,
        LB_SETCURSEL = 0x186, LB_GETCURSEL = 0x188, LB_GETTEXT = 0x189, LB_GETTEXTLEN = 0x18A, LB_GETCOUNT = 0x18B,
        LB_FINDSTRING = 0x18F, LB_GETITEMDATA = 0x199, LB_SETITEMDATA = 0x19A, LB_FINDSTRINGEXACT = 0x1A2;
    public const uint CB_ADDSTRING = 0x143, CB_DELETESTRING = 0x144, CB_GETCOUNT = 0x146, CB_GETCURSEL = 0x147,
        CB_GETLBTEXT = 0x148, CB_GETLBTEXTLEN = 0x149, CB_INSERTSTRING = 0x14A, CB_RESETCONTENT = 0x14B,
        CB_FINDSTRING = 0x14C, CB_SETCURSEL = 0x14E, CB_GETITEMDATA = 0x150, CB_SETITEMDATA = 0x151,
        CB_FINDSTRINGEXACT = 0x158;
    public const uint BN_CLICKED = 0;

    /// <summary>Per-control state (list items, check state, selection).</summary>
    public sealed class ControlData
    {
        public readonly List<(string text, uint data)> Items = [];
        public int Selected = -1;
        public uint Check, SelStart, SelEnd, Limit = 30000;
        public bool Pressed; // button: pressed with the mouse and holding the capture
        public bool Modified;
        public bool WantsVScroll; // list box created with WS_VSCROLL: the bar is shown only while needed
    }

    static ControlData Data(Window w)
    {
        string key = "user32.ctl." + w.Handle;
        if (!E.State.TryGetValue(key, out var d)) E.State[key] = d = new ControlData();
        return (ControlData)d;
    }

    static uint Lb(int v) => (uint)v;
    const uint LB_ERR = 0xFFFFFFFF;

    /// <summary>Window procedure of the system control classes.</summary>
    public static uint ControlProcCore(uint hwnd, uint msg, uint wp, uint lp, bool wide)
    {
        var w = Win(hwnd);
        if (w == null) return 0;
        string cls = w.Class.Name.ToUpperInvariant();
        var d = Data(w);
        uint type = w.Style & 0xF;

        // As on Windows, group boxes and static controls without SS_NOTIFY are transparent to the mouse:
        // clicks go to the window below (e.g. the buttons and lists inside a group box)
        if (msg == WM_NCHITTEST && ((cls == "BUTTON" && type == 7) || (cls == "STATIC" && (w.Style & 0x100) == 0)))
            return HTTRANSPARENT;

        if (msg == WM_PAINT)
        {
            uint ps = E.ProcessHeap.Alloc(64, true);
            uint hdc = BeginPaintCore(w, ps);
            try
            {
                PaintControl(w, cls, hdc, d);
            }
            finally
            {
                ReleaseDcCore(hdc);
                E.ProcessHeap.Free(ps);
            }
            return 0;
        }
        if (msg == WM_ERASEBKGND) return 1;
        if (msg == WM_NCDESTROY) E.State.Remove("user32.ctl." + w.Handle);

        switch (cls)
        {
            case "BUTTON":
                switch (msg)
                {
                    case WM_LBUTTONDOWN:
                        Ui.Capture = hwnd;
                        d.Pressed = true;
                        return 0;
                    case WM_CAPTURECHANGED:
                        d.Pressed = false; // like Windows: a button that loses the capture is no longer pressed
                        return 0;
                    case WM_LBUTTONUP:
                    {
                        // clicked only if it was pressed and kept the capture (not by a stray button-up message)
                        bool pressed = d.Pressed;
                        d.Pressed = false;
                        if (Ui.Capture == hwnd) Ui.Capture = 0;
                        int x = (short)(lp & 0xFFFF), y = (short)(lp >> 16);
                        if (pressed && type != 7 && x >= 0 && y >= 0 && x < w.ClientWidth && y < w.ClientHeight && (w.Style & WS_DISABLED) == 0)
                            Send(w, BM_CLICK, 0, 0, wide);
                        return 0;
                    }
                    case WM_KEYUP when wp == ' ':
                        Send(w, BM_CLICK, 0, 0, wide);
                        return 0;
                    case WM_GETDLGCODE:
                        return type == 1 ? 0x10u : type == 0 ? 0x20u : 0; // DLGC_DEFPUSHBUTTON / DLGC_UNDEFPUSHBUTTON
                    case BM_GETCHECK: return d.Check;
                    case BM_SETCHECK:
                        d.Check = wp;
                        Invalidate(w, null, true);
                        return 0;
                    case BM_GETSTATE: return d.Check;
                    case BM_SETSTATE: return 0;
                    case BM_CLICK:
                        if (type is 3 or 6) d.Check = type == 6 ? (d.Check + 1) % 3 : d.Check ^ 1;
                        if (type == 9)
                        {
                            if (w.Parent != null)
                                foreach (var s in w.Parent.Children.Where(c => c.Class == w.Class && (c.Style & 0xF) == 9)) Data(s).Check = 0;
                            d.Check = 1;
                        }
                        if (w.Parent != null) Send(w.Parent, WM_COMMAND, (BN_CLICKED << 16) | (w.Id & 0xFFFF), hwnd);
                        return 0;
                }
                break;
            case "EDIT":
                switch (msg)
                {
                    case WM_CHAR:
                    {
                        if ((w.Style & 0x800) != 0) return 0; // ES_READONLY
                        char c = (char)wp;
                        int end = w.Text.Length;
                        int s0 = (int)Math.Min(Math.Min(d.SelStart, d.SelEnd), (uint)end), s1 = (int)Math.Min(Math.Max(d.SelStart, d.SelEnd), (uint)end);
                        if (s0 == s1 && d.SelStart == 0 && d.SelEnd == 0 && end > 0 && !d.Modified) s0 = s1 = end; // caret at the end
                        if (c == '\b')
                        {
                            if (s0 == s1 && s0 > 0) s0--;
                            w.Text = w.Text[..s0] + w.Text[s1..];
                        }
                        else if (c == '\r' && (w.Style & 0x4) != 0)
                        {
                            w.Text = w.Text[..s0] + "\r\n" + w.Text[s1..];
                            s0 += 2;
                        }
                        else if (c >= ' ' && w.Text.Length < d.Limit)
                        {
                            if ((w.Style & 0x2000) != 0 && !char.IsAsciiDigit(c)) return 0; // ES_NUMBER
                            w.Text = w.Text[..s0] + c + w.Text[s1..];
                            s0++;
                        }
                        else return 0;
                        d.SelStart = d.SelEnd = (uint)s0;
                        d.Modified = true;
                        Invalidate(w, null, true);
                        if (w.Parent != null) Send(w.Parent, WM_COMMAND, (0x300u << 16) | (w.Id & 0xFFFF), hwnd); // EN_CHANGE
                        return 0;
                    }
                    case WM_GETDLGCODE:
                        return 0x80 | 0x4 | 0x1; // DLGC_HASSETSEL | DLGC_WANTCHARS | DLGC_WANTARROWS
                    case EM_GETSEL:
                        if (wp != 0) M.Write32(wp, d.SelStart);
                        if (lp != 0) M.Write32(lp, d.SelEnd);
                        return (d.SelStart & 0xFFFF) | (d.SelEnd << 16);
                    case EM_SETSEL:
                    {
                        int len = w.Text.Length;
                        int s = (int)wp, e = (int)lp;
                        if (s < 0)
                        {
                            d.SelStart = d.SelEnd = (uint)len;
                            return 0;
                        }
                        if (e < 0 || e > len) e = len;
                        d.SelStart = (uint)Math.Min(s, len);
                        d.SelEnd = (uint)e;
                        return 0;
                    }
                    case EM_REPLACESEL:
                    {
                        string ins = ReadText(lp, wide);
                        int s = (int)Math.Min(d.SelStart, d.SelEnd), e = (int)Math.Max(d.SelStart, d.SelEnd);
                        s = Math.Min(s, w.Text.Length);
                        e = Math.Min(e, w.Text.Length);
                        w.Text = w.Text[..s] + ins + w.Text[e..];
                        d.SelStart = d.SelEnd = (uint)(s + ins.Length);
                        d.Modified = true;
                        Invalidate(w, null, true);
                        return 0;
                    }
                    case EM_GETLINECOUNT: return (uint)Math.Max(1, w.Text.Split('\n').Length);
                    case EM_GETMODIFY: return d.Modified ? 1u : 0u;
                    case EM_SETMODIFY: d.Modified = wp != 0; return 0;
                    case EM_LIMITTEXT: d.Limit = wp == 0 ? 0x7FFFFFFE : wp; return 0;
                    case EM_GETLIMITTEXT: return d.Limit;
                    case EM_SETREADONLY: return 1;
                    case WM_SETTEXT:
                        d.SelStart = d.SelEnd = 0;
                        d.Modified = false;
                        break;
                }
                break;
            case "LISTBOX" or "COMBOBOX" or "COMBOLBOX":
            {
                bool cb = cls == "COMBOBOX";
                uint m = msg;
                if (cb) m = msg switch
                {
                    CB_ADDSTRING => LB_ADDSTRING, CB_INSERTSTRING => LB_INSERTSTRING, CB_DELETESTRING => LB_DELETESTRING,
                    CB_RESETCONTENT => LB_RESETCONTENT, CB_SETCURSEL => LB_SETCURSEL, CB_GETCURSEL => LB_GETCURSEL,
                    CB_GETLBTEXT => LB_GETTEXT, CB_GETLBTEXTLEN => LB_GETTEXTLEN, CB_GETCOUNT => LB_GETCOUNT,
                    CB_FINDSTRING => LB_FINDSTRING, CB_GETITEMDATA => LB_GETITEMDATA, CB_SETITEMDATA => LB_SETITEMDATA,
                    CB_FINDSTRINGEXACT => LB_FINDSTRINGEXACT, _ => 0,
                };
                bool sorted = cb ? (w.Style & 0x100) != 0 : (w.Style & 0x2) != 0; // CBS_SORT / LBS_SORT
                if (msg == WM_CREATE && !cb)
                {
                    d.WantsVScroll = (w.Style & WS_VSCROLL) != 0;
                    UpdateListScrollBar(w, d);
                }
                if (msg == WM_LBUTTONDOWN && !cb)
                {
                    int index = (short)(lp >> 16) / 16;
                    if (index < d.Items.Count && index != d.Selected)
                    {
                        d.Selected = index;
                        Invalidate(w, null, true);
                        if ((w.Style & 0x1) != 0 && w.Parent != null) Send(w.Parent, WM_COMMAND, (1u << 16) | (w.Id & 0xFFFF), hwnd); // LBN_SELCHANGE
                    }
                    return 0;
                }
                if (msg == WM_LBUTTONDBLCLK && !cb && (w.Style & 0x1) != 0 && w.Parent != null)
                {
                    Send(w.Parent, WM_COMMAND, (2u << 16) | (w.Id & 0xFFFF), hwnd); // LBN_DBLCLK
                    return 0;
                }
                switch (m)
                {
                    case LB_ADDSTRING:
                    {
                        string s = ReadText(lp, wide);
                        int at = sorted ? d.Items.FindIndex(i => string.Compare(i.text, s, StringComparison.OrdinalIgnoreCase) > 0) : -1;
                        if (at < 0) at = d.Items.Count;
                        d.Items.Insert(at, (s, 0));
                        if (!cb) UpdateListScrollBar(w, d);
                        Invalidate(w, null, true);
                        return Lb(at);
                    }
                    case LB_INSERTSTRING:
                    {
                        int at = (int)wp < 0 || (int)wp > d.Items.Count ? d.Items.Count : (int)wp;
                        d.Items.Insert(at, (ReadText(lp, wide), 0));
                        if (!cb) UpdateListScrollBar(w, d);
                        Invalidate(w, null, true);
                        return Lb(at);
                    }
                    case LB_DELETESTRING:
                        if (wp >= d.Items.Count) return LB_ERR;
                        d.Items.RemoveAt((int)wp);
                        if (d.Selected >= d.Items.Count) d.Selected = -1;
                        if (!cb) UpdateListScrollBar(w, d);
                        Invalidate(w, null, true);
                        return Lb(d.Items.Count);
                    case LB_RESETCONTENT:
                        d.Items.Clear();
                        d.Selected = -1;
                        if (cb) w.Text = "";
                        if (!cb) UpdateListScrollBar(w, d);
                        Invalidate(w, null, true);
                        return 0;
                    case LB_SETCURSEL:
                        d.Selected = (int)wp < d.Items.Count ? (int)wp : -1;
                        if (cb) w.Text = d.Selected >= 0 ? d.Items[d.Selected].text : "";
                        Invalidate(w, null, true);
                        return d.Selected < 0 && wp != 0xFFFFFFFF ? LB_ERR : Lb(d.Selected);
                    case LB_GETCURSEL: return d.Selected < 0 ? LB_ERR : Lb(d.Selected);
                    case LB_GETTEXT:
                        if (wp >= d.Items.Count) return LB_ERR;
                        return (uint)WriteText(lp, d.Items[(int)wp].text, 0x7FFFFFFF, wide);
                    case LB_GETTEXTLEN: return wp < d.Items.Count ? (uint)d.Items[(int)wp].text.Length : LB_ERR;
                    case LB_GETCOUNT: return Lb(d.Items.Count);
                    case LB_GETITEMDATA: return wp < d.Items.Count ? d.Items[(int)wp].data : LB_ERR;
                    case LB_SETITEMDATA:
                        if (wp >= d.Items.Count) return LB_ERR;
                        d.Items[(int)wp] = (d.Items[(int)wp].text, lp);
                        return 0;
                    case LB_FINDSTRING or LB_FINDSTRINGEXACT:
                    {
                        string s = ReadText(lp, wide);
                        int start = (int)wp < 0 ? 0 : (int)wp + 1;
                        for (int k = 0; k < d.Items.Count; k++)
                        {
                            int i = (start + k) % d.Items.Count;
                            var t = d.Items[i].text;
                            if (m == LB_FINDSTRINGEXACT ? t.Equals(s, StringComparison.OrdinalIgnoreCase) : t.StartsWith(s, StringComparison.OrdinalIgnoreCase))
                                return Lb(i);
                        }
                        return LB_ERR;
                    }
                }
                break;
            }
        }
        return DefWindowProcCore(hwnd, msg, wp, lp, wide);
    }

    const int ListItemHeight = 16;

    /// <summary>
    /// As on Windows, a list box shows its vertical scroll bar only while the items do not fit
    /// (LBS_DISABLENOSCROLL keeps it); hiding it removes WS_VSCROLL and widens the client area.
    /// </summary>
    static void UpdateListScrollBar(Window w, ControlData d)
    {
        if (!d.WantsVScroll) return;
        int height = w.Height - w.Insets.t - w.Insets.b;
        bool show = (w.Style & 0x1000) != 0 || d.Items.Count * ListItemHeight > height;
        uint style = show ? w.Style | WS_VSCROLL : w.Style & ~WS_VSCROLL;
        if (style == w.Style) return;
        w.Style = style;
        EnsureSurface(w);
    }

    static void PaintControl(Window w, string cls, uint hdc, ControlData d)
    {
        var dc = Gdi32.GetDc(hdc)!;
        var r = ClientRect(w);
        uint type = w.Style & 0xF;
        bool disabled = (w.Style & WS_DISABLED) != 0;
        dc.S.BkMode = Gdi32.TRANSPARENT;
        dc.S.TextColor = SysColors[disabled ? COLOR_GRAYTEXT : COLOR_BTNTEXT];
        string text = w.Text;

        // let the parent choose the background brush (WM_CTLCOLOR*), as on Windows
        uint ctlMsg = cls switch { "EDIT" => WM_CTLCOLOREDIT, "LISTBOX" or "COMBOLBOX" => WM_CTLCOLORLISTBOX, "STATIC" => WM_CTLCOLORSTATIC, _ => WM_CTLCOLORBTN };
        if (cls == "EDIT" && (w.Style & 0x800) != 0) ctlMsg = WM_CTLCOLORSTATIC; // ES_READONLY
        uint brush = w.Parent != null ? Send(w.Parent, ctlMsg, hdc, w.Handle) : 0;
        if (brush == 0 || ResolveBrush(brush) == null) brush = SysColorBrush(ctlMsg is WM_CTLCOLOREDIT or WM_CTLCOLORLISTBOX ? COLOR_WINDOW : COLOR_BTNFACE);
        dc.S.BkMode = Gdi32.TRANSPARENT;

        switch (cls)
        {
            case "STATIC":
            {
                FillRectCore(hdc, r, brush);
                uint ss = w.Style & 0x1F;
                if (ss is 4 or 5 or 6)
                {
                    FillColor(hdc, r, ss == 4 ? COLOR_WINDOWTEXT : ss == 5 ? COLOR_BTNSHADOW : COLOR_WINDOW);
                    break;
                } // SS_BLACKRECT…
                if (ss is 7 or 8 or 9)
                {
                    Frame3D(hdc, r, ss == 7 ? COLOR_WINDOWTEXT : COLOR_BTNSHADOW, ss == 7 ? COLOR_WINDOWTEXT : COLOR_BTNSHADOW);
                    break;
                }
                uint fmt = (ss == 1 ? DT_CENTER : ss == 2 ? DT_RIGHT : 0) | DT_WORDBREAK | ((w.Style & 0x80) != 0 ? DT_NOPREFIX : 0);
                DrawTextIn(hdc, text, r, fmt);
                break;
            }
            case "BUTTON":
                if (type == 7) // BS_GROUPBOX
                {
                    FillRectCore(hdc, r, brush);
                    Frame3D(hdc, new(r.Left, r.Top + 8, r.Right, r.Bottom), COLOR_BTNSHADOW, COLOR_BTNHIGHLIGHT);
                    var (tw, _) = Gdi32.MeasureText(dc, StripPrefix(text));
                    FillRectCore(hdc, new(8, 0, 12 + tw, 16), brush);
                    DrawTextIn(hdc, text, new(10, 0, r.Right, 16), DT_SINGLELINE);
                }
                else if (type is 2 or 3 or 4 or 5 or 6 or 9) // check boxes and radio buttons
                {
                    FillRectCore(hdc, r, brush);
                    int top = (r.Height - 13) / 2;
                    var box = new Gdi32.GdiRect(0, top, 13, top + 13);
                    FillColor(hdc, box, COLOR_WINDOW);
                    Frame3D(hdc, box, COLOR_BTNSHADOW, COLOR_BTNSHADOW);
                    if (d.Check != 0) FillColor(hdc, new(3, top + 3, 10, top + 10), d.Check == 2 ? COLOR_GRAYTEXT : COLOR_WINDOWTEXT);
                    DrawTextIn(hdc, text, new(17, 0, r.Right, r.Bottom), DT_SINGLELINE | DT_VCENTER);
                }
                else // push buttons
                {
                    FillColor(hdc, r, COLOR_BTNFACE);
                    Frame3D(hdc, r, COLOR_BTNHIGHLIGHT, COLOR_3DDKSHADOW);
                    Frame3D(hdc, new(r.Left + 1, r.Top + 1, r.Right - 1, r.Bottom - 1), COLOR_BTNFACE, COLOR_BTNSHADOW);
                    if (type == 1) Frame3D(hdc, new(r.Left - 1, r.Top - 1, r.Right + 1, r.Bottom + 1), COLOR_WINDOWTEXT, COLOR_WINDOWTEXT);
                    DrawTextIn(hdc, text, r, DT_CENTER | DT_VCENTER | DT_SINGLELINE);
                }
                break;
            case "EDIT":
                FillRectCore(hdc, r, brush);
                dc.S.TextColor = SysColors[disabled ? COLOR_GRAYTEXT : COLOR_WINDOWTEXT];
                if ((w.Style & 0x20) != 0) text = new string('●', text.Length); // ES_PASSWORD
                DrawTextIn(hdc, text, new(r.Left + 2, r.Top + 1, r.Right - 2, r.Bottom),
                    ((w.Style & 0x4) != 0 ? DT_WORDBREAK : DT_SINGLELINE) | DT_NOPREFIX | ((w.Style & 3) == 1 ? DT_CENTER : (w.Style & 3) == 2 ? DT_RIGHT : 0));
                break;
            case "LISTBOX" or "COMBOLBOX":
            {
                FillRectCore(hdc, r, brush);
                int y = 0;
                for (int i = 0; i < d.Items.Count && y < r.Bottom; i++, y += ListItemHeight)
                {
                    bool sel = i == d.Selected;
                    if (sel) FillColor(hdc, new(0, y, r.Right, y + 16), COLOR_HIGHLIGHT);
                    dc.S.TextColor = SysColors[sel ? COLOR_HIGHLIGHTTEXT : COLOR_WINDOWTEXT];
                    DrawTextIn(hdc, d.Items[i].text, new(2, y, r.Right, y + 16), DT_SINGLELINE | DT_NOPREFIX);
                }
                break;
            }
            case "COMBOBOX":
            {
                FillColor(hdc, r, COLOR_WINDOW);
                Frame3D(hdc, r, COLOR_BTNSHADOW, COLOR_BTNHIGHLIGHT);
                int h = Math.Min(r.Height, 24);
                var arrow = new Gdi32.GdiRect(r.Right - 18, 1, r.Right - 1, h - 1);
                FillColor(hdc, arrow, COLOR_BTNFACE);
                dc.S.TextColor = SysColors[COLOR_WINDOWTEXT];
                DrawTextIn(hdc, text, new(3, 0, r.Right - 20, h), DT_SINGLELINE | DT_VCENTER | DT_NOPREFIX);
                DrawTextIn(hdc, "v", arrow, DT_SINGLELINE | DT_VCENTER | DT_CENTER);
                break;
            }
            default:
                FillRectCore(hdc, r, brush);
                break;
        }
    }

    static void DrawTextIn(uint hdc, string text, Gdi32.GdiRect r, uint fmt)
    {
        uint p = E.ProcessHeap.Alloc(16);
        Gdi32.WriteRect(p, r);
        DrawTextCore(hdc, text, p, fmt);
        E.ProcessHeap.Free(p);
    }
}
