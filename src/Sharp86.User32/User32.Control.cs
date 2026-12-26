using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>
/// user32.dll: the system window classes BUTTON, STATIC, EDIT, LISTBOX and COMBOBOX: enough state and painting
/// for programs that create and query standard controls (no keyboard or mouse input in a headless run).
/// </content>
public static partial class User32
{
    public const uint BM_GETCHECK = 0xF0;
    public const uint BM_SETCHECK = 0xF1;
    public const uint BM_GETSTATE = 0xF2;
    public const uint BM_SETSTATE = 0xF3;
    public const uint BM_CLICK = 0xF5;
    public const uint EM_GETSEL = 0xB0;
    public const uint EM_SETSEL = 0xB1;
    public const uint EM_GETMODIFY = 0xB8;
    public const uint EM_SETMODIFY = 0xB9;
    public const uint EM_GETLINECOUNT = 0xBA;
    public const uint EM_REPLACESEL = 0xC2;
    public const uint EM_LIMITTEXT = 0xC5;
    public const uint EM_SETREADONLY = 0xCF;
    public const uint EM_GETLIMITTEXT = 0xD5;
    public const uint LB_ADDSTRING = 0x180;
    public const uint LB_INSERTSTRING = 0x181;
    public const uint LB_DELETESTRING = 0x182;
    public const uint LB_RESETCONTENT = 0x184;
    public const uint LB_SETCURSEL = 0x186;
    public const uint LB_GETCURSEL = 0x188;
    public const uint LB_GETTEXT = 0x189;
    public const uint LB_GETTEXTLEN = 0x18A;
    public const uint LB_GETCOUNT = 0x18B;
    public const uint LB_FINDSTRING = 0x18F;
    public const uint LB_GETITEMDATA = 0x199;
    public const uint LB_SETITEMDATA = 0x19A;
    public const uint LB_FINDSTRINGEXACT = 0x1A2;
    public const uint CB_ADDSTRING = 0x143;
    public const uint CB_DELETESTRING = 0x144;
    public const uint CB_GETCOUNT = 0x146;
    public const uint CB_GETCURSEL = 0x147;
    public const uint CB_GETLBTEXT = 0x148;
    public const uint CB_GETLBTEXTLEN = 0x149;
    public const uint CB_INSERTSTRING = 0x14A;
    public const uint CB_RESETCONTENT = 0x14B;
    public const uint CB_FINDSTRING = 0x14C;
    public const uint CB_SETCURSEL = 0x14E;
    public const uint CB_GETITEMDATA = 0x150;
    public const uint CB_SETITEMDATA = 0x151;
    public const uint CB_FINDSTRINGEXACT = 0x158;
    public const uint BN_CLICKED = 0;

    private const uint LB_ERR = 0xFFFFFFFF;

    /// <summary>Window procedure of the system control classes.</summary>
    public static uint ControlProcCore(uint hwnd, uint msg, uint wp, uint lp, bool wide)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return 0;
        }

        string cls = w.Class.Name.ToUpperInvariant();
        var d = Data(w);
        uint type = w.Style & 0xF;

        // As on Windows, group boxes and static controls without SS_NOTIFY are transparent to the mouse:
        // clicks go to the window below (e.g. the buttons and lists inside a group box)
        if (msg == WM_NCHITTEST && ((cls == "BUTTON" && type == 7) || (cls == "STATIC" && (w.Style & 0x100) == 0)))
        {
            return HTTRANSPARENT;
        }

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

        if (msg == WM_ERASEBKGND)
        {
            return 1;
        }

        if (msg == WM_NCDESTROY)
        {
            E.State.Remove("user32.ctl." + w.Handle);
        }

        switch (cls)
        {
            case "BUTTON":
                switch (msg)
                {
                    case WM_LBUTTONDOWN:
                        Ui.Capture = hwnd;
                        d.Pressed = true;
                        Send(w, BM_SETSTATE, 1, 0, wide); // a message, because programs with their own window procedure rely on it
                        return 0;
                    case WM_CAPTURECHANGED:
                        d.Pressed = false; // like Windows: a button that loses the capture is no longer pressed
                        Send(w, BM_SETSTATE, 0, 0, wide);
                        return 0;
                    case WM_SETFOCUS or WM_KILLFOCUS or WM_ENABLE:
                        Invalidate(w, null, true);
                        return 0;
                    case WM_LBUTTONUP:
                        {
                            // clicked only if it was pressed and kept the capture (not by a stray button-up message)
                            bool pressed = d.Pressed;
                            d.Pressed = false;
                            Send(w, BM_SETSTATE, 0, 0, wide);
                            if (Ui.Capture == hwnd)
                            {
                                Ui.Capture = 0;
                            }

                            int x = (short)(lp & 0xFFFF), y = (short)(lp >> 16);
                            if (pressed && type != 7 && x >= 0 && y >= 0 && x < w.ClientWidth && y < w.ClientHeight && (w.Style & WS_DISABLED) == 0)
                            {
                                Send(w, BM_CLICK, 0, 0, wide);
                            }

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
                    case BM_GETSTATE: return d.Check | (d.Highlighted ? 4u : 0); // BST_PUSHED
                    case BM_SETSTATE:
                        d.Highlighted = wp != 0;
                        Invalidate(w, null, true);
                        return 0;
                    case BM_CLICK:
                        if (type is 3 or 6)
                        {
                            d.Check = type == 6 ? (d.Check + 1) % 3 : d.Check ^ 1;
                        }

                        if (type == 9)
                        {
                            if (w.Parent != null)
                            {
                                foreach (var s in w.Parent.Children.Where(c => c.Class == w.Class && (c.Style & 0xF) == 9))
                                {
                                    Data(s).Check = 0;
                                }
                            }

                            d.Check = 1;
                        }

                        if (w.Parent != null)
                        {
                            Send(w.Parent, WM_COMMAND, (BN_CLICKED << 16) | (w.Id & 0xFFFF), hwnd);
                        }

                        return 0;
                }

                break;
            case "EDIT":
                switch (msg)
                {
                    case WM_CHAR:
                        {
                            if ((w.Style & 0x800) != 0)
                            {
                                return 0; // ES_READONLY
                            }

                            char c = (char)wp;
                            int end = w.Text.Length;
                            int s0 = (int)Math.Min(Math.Min(d.SelStart, d.SelEnd), (uint)end), s1 = (int)Math.Min(Math.Max(d.SelStart, d.SelEnd), (uint)end);
                            if (s0 == s1 && d.SelStart == 0 && d.SelEnd == 0 && end > 0 && !d.Modified)
                            {
                                s0 = s1 = end; // caret at the end
                            }

                            if (c == '\b')
                            {
                                if (s0 == s1 && s0 > 0)
                                {
                                    s0--;
                                }

                                w.Text = w.Text[..s0] + w.Text[s1..];
                            }
                            else if (c == '\r' && (w.Style & 0x4) != 0)
                            {
                                w.Text = w.Text[..s0] + "\r\n" + w.Text[s1..];
                                s0 += 2;
                            }
                            else if (c >= ' ' && w.Text.Length < d.Limit)
                            {
                                if ((w.Style & 0x2000) != 0 && !char.IsAsciiDigit(c))
                                {
                                    return 0; // ES_NUMBER
                                }

                                w.Text = w.Text[..s0] + c + w.Text[s1..];
                                s0++;
                            }
                            else
                            {
                                return 0;
                            }

                            d.SelStart = d.SelEnd = (uint)s0;
                            d.Modified = true;
                            Invalidate(w, null, true);
                            if (w.Parent != null)
                            {
                                Send(w.Parent, WM_COMMAND, (0x300u << 16) | (w.Id & 0xFFFF), hwnd); // EN_CHANGE
                            }

                            return 0;
                        }

                    case WM_GETDLGCODE:
                        return 0x80 | 0x4 | 0x1; // DLGC_HASSETSEL | DLGC_WANTCHARS | DLGC_WANTARROWS
                    case EM_GETSEL:
                        M.WriteOptional32(wp, d.SelStart);
                        M.WriteOptional32(lp, d.SelEnd);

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

                            if (e < 0 || e > len)
                            {
                                e = len;
                            }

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
                    if (cb)
                    {
                        m = msg switch
                        {
                            CB_ADDSTRING => LB_ADDSTRING,
                            CB_INSERTSTRING => LB_INSERTSTRING,
                            CB_DELETESTRING => LB_DELETESTRING,
                            CB_RESETCONTENT => LB_RESETCONTENT,
                            CB_SETCURSEL => LB_SETCURSEL,
                            CB_GETCURSEL => LB_GETCURSEL,
                            CB_GETLBTEXT => LB_GETTEXT,
                            CB_GETLBTEXTLEN => LB_GETTEXTLEN,
                            CB_GETCOUNT => LB_GETCOUNT,
                            CB_FINDSTRING => LB_FINDSTRING,
                            CB_GETITEMDATA => LB_GETITEMDATA,
                            CB_SETITEMDATA => LB_SETITEMDATA,
                            CB_FINDSTRINGEXACT => LB_FINDSTRINGEXACT,
                            _ => 0,
                        };
                    }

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
                            if ((w.Style & 0x1) != 0 && w.Parent != null)
                            {
                                Send(w.Parent, WM_COMMAND, (1u << 16) | (w.Id & 0xFFFF), hwnd); // LBN_SELCHANGE
                            }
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
                                int at = sorted ? d.Items.FindIndex(i => string.Compare(i.Text, s, StringComparison.OrdinalIgnoreCase) > 0) : -1;
                                if (at < 0)
                                {
                                    at = d.Items.Count;
                                }

                                d.Items.Insert(at, (s, 0));
                                if (!cb)
                                {
                                    UpdateListScrollBar(w, d);
                                }

                                Invalidate(w, null, true);
                                return Lb(at);
                            }

                        case LB_INSERTSTRING:
                            {
                                int at = (int)wp < 0 || (int)wp > d.Items.Count ? d.Items.Count : (int)wp;
                                d.Items.Insert(at, (ReadText(lp, wide), 0));
                                if (!cb)
                                {
                                    UpdateListScrollBar(w, d);
                                }

                                Invalidate(w, null, true);
                                return Lb(at);
                            }

                        case LB_DELETESTRING:
                            if (wp >= d.Items.Count)
                            {
                                return LB_ERR;
                            }

                            d.Items.RemoveAt((int)wp);
                            if (d.Selected >= d.Items.Count)
                            {
                                d.Selected = -1;
                            }

                            if (!cb)
                            {
                                UpdateListScrollBar(w, d);
                            }

                            Invalidate(w, null, true);
                            return Lb(d.Items.Count);
                        case LB_RESETCONTENT:
                            d.Items.Clear();
                            d.Selected = -1;
                            if (cb)
                            {
                                w.Text = string.Empty;
                            }

                            if (!cb)
                            {
                                UpdateListScrollBar(w, d);
                            }

                            Invalidate(w, null, true);
                            return 0;
                        case LB_SETCURSEL:
                            d.Selected = (int)wp < d.Items.Count ? (int)wp : -1;
                            if (cb)
                            {
                                w.Text = d.Selected >= 0 ? d.Items[d.Selected].Text : string.Empty;
                            }

                            Invalidate(w, null, true);
                            return d.Selected < 0 && wp != 0xFFFFFFFF ? LB_ERR : Lb(d.Selected);
                        case LB_GETCURSEL: return d.Selected < 0 ? LB_ERR : Lb(d.Selected);
                        case LB_GETTEXT:
                            if (wp >= d.Items.Count)
                            {
                                return LB_ERR;
                            }

                            return (uint)WriteText(lp, d.Items[(int)wp].Text, 0x7FFFFFFF, wide);
                        case LB_GETTEXTLEN: return wp < d.Items.Count ? (uint)d.Items[(int)wp].Text.Length : LB_ERR;
                        case LB_GETCOUNT: return Lb(d.Items.Count);
                        case LB_GETITEMDATA: return wp < d.Items.Count ? d.Items[(int)wp].Data : LB_ERR;
                        case LB_SETITEMDATA:
                            if (wp >= d.Items.Count)
                            {
                                return LB_ERR;
                            }

                            d.Items[(int)wp] = (d.Items[(int)wp].Text, lp);
                            return 0;
                        case LB_FINDSTRING or LB_FINDSTRINGEXACT:
                            {
                                string s = ReadText(lp, wide);
                                int start = (int)wp < 0 ? 0 : (int)wp + 1;
                                for (int k = 0; k < d.Items.Count; k++)
                                {
                                    int i = (start + k) % d.Items.Count;
                                    var t = d.Items[i].Text;
                                    if (m == LB_FINDSTRINGEXACT ? t.Equals(s, StringComparison.OrdinalIgnoreCase) : t.StartsWith(s, StringComparison.OrdinalIgnoreCase))
                                    {
                                        return Lb(i);
                                    }
                                }

                                return LB_ERR;
                            }
                    }

                    break;
                }
        }

        return DefWindowProcCore(hwnd, msg, wp, lp, wide);
    }

    private static ControlData Data(Window w)
    {
        string key = "user32.ctl." + w.Handle;
        if (!E.State.TryGetValue(key, out var d))
        {
            E.State[key] = d = new ControlData();
        }

        return (ControlData)d;
    }

    private static uint Lb(int v) => (uint)v;

    /// <summary>Per-control state (list items, check state, selection).</summary>
    public sealed class ControlData
    {
        public readonly List<(string Text, uint Data)> Items = [];
        public int Selected = -1;
        public uint Check;
        public uint SelStart;
        public uint SelEnd;
        public uint Limit = 30000;
        public bool Pressed; // button: pressed with the mouse and holding the capture
        public bool Highlighted; // button: looks pressed (BM_SETSTATE)
        public bool Modified;
        public bool WantsVScroll; // list box created with WS_VSCROLL: the bar is shown only while needed
    }
}
