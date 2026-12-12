using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>
/// Dialog boxes: DLGTEMPLATE/DLGTEMPLATEEX parsing, control creation, DefDlgProc and the modal loop.
/// In a headless run nobody can press a button, so a modal dialog that waits for input gets WM_CLOSE
/// (which DefDlgProc turns into IDCANCEL); if it still does not end, it is ended with IDCANCEL.
/// </summary>
public static partial class User32Shared
{
    public const int DWL_MSGRESULT = 0, DWL_DLGPROC = 4, DWL_USER = 8, DLGWINDOWEXTRA = 30;
    public const uint DS_SETFONT = 0x40, DS_MODALFRAME = 0x80, DS_CENTER = 0x800, DS_CENTERMOUSE = 0x1000, DS_CONTROL = 0x400;
    /// <summary>Dialog base units of "MS Shell Dlg" 8 pt at 96 DPI.</summary>
    public const int DlgBaseX = 6, DlgBaseY = 13;

    public sealed class DialogState { public bool Modal, Ended; public uint Result; public bool AutoClosed; }

    sealed class DlgItem
    {
        public uint Style, ExStyle, Id, CreationData;
        public int X, Y, Cx, Cy;
        public string Class = "", Title = "";
    }

    sealed class DlgTemplate
    {
        public uint Style, ExStyle;
        public int X, Y, Cx, Cy;
        public ResId? Menu;
        public string? Class;
        public string Title = "";
        public readonly List<DlgItem> Items = [];
    }

    static (ResId? id, uint next) ReadSzOrOrd(uint p)
    {
        ushort first = M.Read16(p);
        if (first == 0) return (null, p + 2);
        if (first == 0xFFFF) return (ResId.FromId(M.Read16(p + 2)), p + 4);
        string s = M.ReadUtf16(p);
        return (new ResId(0, s), p + (uint)(s.Length + 1) * 2);
    }

    static string ControlClass(ResId? id) => id switch
    {
        { IsId: true, Id: 0x80 } => "BUTTON",
        { IsId: true, Id: 0x81 } => "EDIT",
        { IsId: true, Id: 0x82 } => "STATIC",
        { IsId: true, Id: 0x83 } => "LISTBOX",
        { IsId: true, Id: 0x84 } => "SCROLLBAR",
        { IsId: true, Id: 0x85 } => "COMBOBOX",
        { IsId: false } r => r.Name!,
        _ => "STATIC",
    };

    static DlgTemplate ParseTemplate(uint p)
    {
        var t = new DlgTemplate();
        bool ex = M.Read16(p) == 1 && M.Read16(p + 2) == 0xFFFF;
        int count;
        if (ex)
        {
            t.ExStyle = M.Read32(p + 8);
            t.Style = M.Read32(p + 12);
            count = M.Read16(p + 16);
            t.X = (short)M.Read16(p + 18); t.Y = (short)M.Read16(p + 20); t.Cx = (short)M.Read16(p + 22); t.Cy = (short)M.Read16(p + 24);
            p += 26;
        }
        else
        {
            t.Style = M.Read32(p);
            t.ExStyle = M.Read32(p + 4);
            count = M.Read16(p + 8);
            t.X = (short)M.Read16(p + 10); t.Y = (short)M.Read16(p + 12); t.Cx = (short)M.Read16(p + 14); t.Cy = (short)M.Read16(p + 16);
            p += 18;
        }
        (t.Menu, p) = ReadSzOrOrd(p);
        ResId? cls;
        (cls, p) = ReadSzOrOrd(p);
        t.Class = cls is { IsId: false } c ? c.Name : cls is { IsId: true } a ? "#" + a.Id : null;
        t.Title = M.ReadUtf16(p);
        p += (uint)(t.Title.Length + 1) * 2;
        if ((t.Style & DS_SETFONT) != 0)
        {
            p += ex ? 6u : 2u; // point size (+ weight, italic, charset)
            string face = M.ReadUtf16(p);
            p += (uint)(face.Length + 1) * 2;
        }
        for (int i = 0; i < count; i++)
        {
            p = (p + 3) & ~3u;
            var it = new DlgItem();
            if (ex)
            {
                it.ExStyle = M.Read32(p + 4);
                it.Style = M.Read32(p + 8);
                it.X = (short)M.Read16(p + 12); it.Y = (short)M.Read16(p + 14); it.Cx = (short)M.Read16(p + 16); it.Cy = (short)M.Read16(p + 18);
                it.Id = M.Read32(p + 20);
                p += 24;
            }
            else
            {
                it.Style = M.Read32(p);
                it.ExStyle = M.Read32(p + 4);
                it.X = (short)M.Read16(p + 8); it.Y = (short)M.Read16(p + 10); it.Cx = (short)M.Read16(p + 12); it.Cy = (short)M.Read16(p + 14);
                it.Id = M.Read16(p + 16);
                p += 18;
            }
            ResId? icls, ititle;
            (icls, p) = ReadSzOrOrd(p);
            (ititle, p) = ReadSzOrOrd(p);
            it.Class = ControlClass(icls);
            it.Title = ititle is { IsId: false } tt ? tt.Name! : "";
            ushort extra = M.Read16(p);
            if (extra > 0) it.CreationData = p;
            p += 2u + extra;
            t.Items.Add(it);
        }
        return t;
    }

    static int DluX(int v) => v * DlgBaseX / 4;
    static int DluY(int v) => v * DlgBaseY / 8;

    /// <summary>Creates a dialog from a template in memory (CreateDialogIndirectParam, DialogBoxIndirectParam).</summary>
    public static uint CreateDialogCore(uint hInst, uint template, uint hOwner, uint dlgProc, uint param, bool wide, bool modal)
    {
        var t = ParseTemplate(template);
        var ui = Ui;
        uint style = t.Style & ~WS_VISIBLE;
        if ((style & DS_MODALFRAME) != 0) t.ExStyle |= WS_EX_DLGMODALFRAME;
        bool child = (style & WS_CHILD) != 0;
        int cw = DluX(t.Cx), ch = DluY(t.Cy);
        bool hasMenu = t.Menu != null && !child;
        var (l, top, r, b) = NcInsets(child ? style : style | ((style & WS_POPUP) == 0 ? WS_CAPTION : 0), t.ExStyle, hasMenu);
        int ww = cw + l + r, wh = ch + top + b;
        int x = DluX(t.X), y = DluY(t.Y);
        var owner = Win(hOwner);
        if (!child && ((t.Style & (DS_CENTER | DS_CENTERMOUSE)) != 0 || (t.X == 0 && t.Y == 0)))
        {
            var (ox, oy, ow, oh) = owner != null ? (WindowOrigin(TopLevelOf(owner)).x, WindowOrigin(TopLevelOf(owner)).y, TopLevelOf(owner).Width, TopLevelOf(owner).Height) : (0, 0, 1920, 1040);
            x = ox + (ow - ww) / 2;
            y = oy + (oh - wh) / 2;
        }
        else if (!child && owner != null)
        {
            var (cx0, cy0) = ClientOrigin(owner);
            x += cx0; y += cy0;
        }

        uint cls = t.Class != null ? (t.Class.StartsWith('#') ? uint.Parse(t.Class[1..]) : AllocText(t.Class, wide)) : 0x8002;
        uint title = AllocText(t.Title, wide);
        uint menu = hasMenu ? LoadMenuCore(hInst, t.Menu!.Value.IsId ? t.Menu.Value.Id : AllocText(t.Menu.Value.Name!, wide), wide) : 0;
        var state = new DialogState { Modal = modal };
        uint hDlg;
        try
        {
            hDlg = CreateWindowCore(t.ExStyle, cls, title, style, x, y, ww, wh, hOwner, menu, hInst, param, wide, w =>
            {
                if (w.Extra.Length < DLGWINDOWEXTRA) Array.Resize(ref w.Extra, DLGWINDOWEXTRA);
                BitConverter.TryWriteBytes(w.Extra.AsSpan(DWL_DLGPROC), dlgProc);
                ui.Dialogs[w.Handle] = state;
            });
        }
        finally
        {
            if (cls >> 16 != 0) E.ProcessHeap.Free(cls);
            E.ProcessHeap.Free(title);
        }
        if (hDlg == 0) return 0;
        var dlg = Win(hDlg)!;
        uint font = G.State.Stock[G.DEFAULT_GUI_FONT];
        dlg.Font = font;
        Trace($"dialog \"{t.Title}\" 0x{hDlg:X}: {t.Items.Count} controls, {cw}x{ch}");

        foreach (var it in t.Items)
        {
            uint c = AllocText(it.Class, true), tx = AllocText(it.Title, true);
            uint h = CreateWindowCore(it.ExStyle | WS_EX_NOPARENTNOTIFY, c, tx, it.Style | WS_CHILD, DluX(it.X), DluY(it.Y), DluX(it.Cx), DluY(it.Cy),
                hDlg, it.Id, hInst, it.CreationData, true);
            E.ProcessHeap.Free(c);
            E.ProcessHeap.Free(tx);
            if (h == 0) { Trace($"  control class \"{it.Class}\" could not be created"); continue; }
            if (Win(h) is { } cw2) Send(cw2, WM_SETFONT, font, 0);
            if (dlg.Destroyed) return 0;
        }

        var firstTab = dlg.Children.FirstOrDefault(c => (c.Style & 0x10000) != 0 && (c.Style & WS_DISABLED) == 0); // WS_TABSTOP
        if (Send(dlg, WM_INITDIALOG, firstTab?.Handle ?? 0, param) != 0 && firstTab != null && !dlg.Destroyed) SetFocusCore(firstTab.Handle);
        if (dlg.Destroyed) return 0;
        if (!state.Ended && ((t.Style & WS_VISIBLE) != 0 || modal)) ShowWindowCore(dlg, SW_SHOW);
        return hDlg;
    }

    /// <summary>Runs the modal loop of a dialog until EndDialog; returns its result.</summary>
    public static uint RunModal(uint hDlg)
    {
        var ui = Ui;
        var dlg = Win(hDlg);
        if (dlg == null || !ui.Dialogs.TryGetValue(hDlg, out var state)) return 0xFFFFFFFF;
        var owner = Win(dlg.Owner);
        bool ownerWasEnabled = owner != null && (owner.Style & WS_DISABLED) == 0;
        if (ownerWasEnabled) owner!.Style |= WS_DISABLED;

        bool Idle()
        {
            TakeScreenshot();
            if (!state.AutoClosed)
            {
                state.AutoClosed = true;
                ui.AutoClosed.Add(hDlg);
                E.Log($"sharp86: dialog \"{dlg.Text}\" waits for user input, which a headless run cannot provide – closing it (WM_CLOSE → IDCANCEL).");
                Post(hDlg, WM_CLOSE, 0, 0);
            }
            else
            {
                E.Log($"sharp86: dialog \"{dlg.Text}\" did not end after WM_CLOSE – ending it with IDCANCEL.");
                state.Ended = true;
                state.Result = IDCANCEL;
                Post(0, WM_NULL, 0, 0);
            }
            return true;
        }

        while (!state.Ended && !dlg.Destroyed)
        {
            var m = WaitMessageCore(0, 0, 0, true, Idle);
            if (m.Message == WM_QUIT) { ui.QuitPosted = true; ui.QuitCode = m.WParam; break; }
            if (HasHooks(WH_GETMESSAGE) || HasHooks(WH_MSGFILTER) || HasHooks(WH_SYSMSGFILTER))
            {
                uint pMsg = E.ProcessHeap.Alloc(28);
                WriteMsg(pMsg, m);
                GetMessageHook(pMsg, true);
                bool filtered = MsgFilter(pMsg, MSGF_DIALOGBOX);
                m = ReadMsg(pMsg);
                E.ProcessHeap.Free(pMsg);
                if (filtered) continue;
            }
            if (!DialogMessageCore(hDlg, m, dlg.Wide)) DispatchCore(m, dlg.Wide);
        }
        uint result = state.Ended ? state.Result : 0;
        if (owner != null && ownerWasEnabled) owner.Style &= ~WS_DISABLED;
        if (!dlg.Destroyed) DestroyWindowCore(dlg);
        if (owner != null && !owner.Destroyed) Activate(owner);
        Trace($"dialog 0x{hDlg:X} ended: {result}");
        return result;
    }

    public static uint DialogBoxCore(uint hInst, uint template, uint hOwner, uint dlgProc, uint param, bool wide)
    {
        uint hDlg = CreateDialogCore(hInst, template, hOwner, dlgProc, param, wide, modal: true);
        if (hDlg == 0) return 0xFFFFFFFF;
        return RunModal(hDlg);
    }

    public static uint DialogTemplate(uint hInst, uint name, bool wide)
    {
        var (data, _) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_DIALOG), Res.Id(name, wide));
        if (data == 0) E.LastError = ERROR_RESOURCE_NAME_NOT_FOUND;
        return data;
    }

    /// <summary>Default dialog procedure: calls the DLGPROC and handles what it leaves to the dialog manager.</summary>
    public static uint DefDlgProcCore(uint hwnd, uint msg, uint wp, uint lp, bool wide)
    {
        var w = Win(hwnd);
        if (w == null) return 0;
        uint dlgProc = w.Extra.Length >= DLGWINDOWEXTRA ? BitConverter.ToUInt32(w.Extra, DWL_DLGPROC) : 0;
        if (dlgProc != 0)
        {
            BitConverter.TryWriteBytes(w.Extra.AsSpan(DWL_MSGRESULT), 0u);
            uint r = E.CallGuest(dlgProc, hwnd, msg, wp, lp);
            if (w.Destroyed) return r;
            if (r != 0)
            {
                if (msg is >= WM_CTLCOLORMSGBOX and <= WM_CTLCOLORSTATIC or WM_INITDIALOG or 0x39 or 0x2E or 0x2F or 0x37) return r;
                return BitConverter.ToUInt32(w.Extra, DWL_MSGRESULT);
            }
        }
        switch (msg)
        {
            case WM_INITDIALOG: return 1;
            case WM_CLOSE:
            {
                var cancel = w.Children.FirstOrDefault(c => c.Id == IDCANCEL);
                Send(w, WM_COMMAND, IDCANCEL, cancel?.Handle ?? 0);
                return 0;
            }
            case WM_ERASEBKGND:
                FillColor(wp, ClientRect(w), COLOR_BTNFACE);
                return 1;
            case WM_NCDESTROY:
                Ui.Dialogs.Remove(hwnd);
                break;
        }
        return DefWindowProcCore(hwnd, msg, wp, lp, wide);
    }

    /// <summary>
    /// IsDialogMessage: keyboard navigation in dialogs. Enter presses the default button (IDOK), Escape sends IDCANCEL,
    /// Tab moves the focus; everything else is dispatched normally. Returns false if the message is not for the dialog.
    /// </summary>
    public static bool DialogMessageCore(uint hDlg, Msg m, bool wide)
    {
        var dlg = Win(hDlg);
        var target = Win(m.Hwnd);
        if (dlg == null || target == null || (target != dlg && !IsDescendant(target, hDlg))) return false;
        if (m.Message == WM_KEYDOWN)
        {
            uint code = target != dlg ? Send(target, WM_GETDLGCODE, m.WParam, 0) : 0;
            switch (m.WParam)
            {
                case VK_RETURN when (code & 0x4) == 0 || (target.Style & 0x4) == 0 || target.Class.Name.ToUpperInvariant() != "EDIT":
                {
                    var def = dlg.Children.FirstOrDefault(c => (c.Style & 0xF) == 1 && c.Class.Name.Equals("BUTTON", StringComparison.OrdinalIgnoreCase));
                    uint id = def?.Id ?? IDOK;
                    Send(dlg, WM_COMMAND, id & 0xFFFF, def?.Handle ?? 0, wide);
                    return true;
                }
                case VK_ESCAPE:
                    Send(dlg, WM_COMMAND, IDCANCEL, dlg.Children.FirstOrDefault(c => c.Id == IDCANCEL)?.Handle ?? 0, wide);
                    return true;
                case VK_TAB:
                {
                    var tabs = dlg.Children.Where(c => (c.Style & 0x10000) != 0 && c.Visible && (c.Style & WS_DISABLED) == 0).ToList();
                    if (tabs.Count > 0)
                    {
                        int i = tabs.FindIndex(c => c.Handle == Ui.Focus);
                        int n = IsDown(VK_SHIFT) ? (i <= 0 ? tabs.Count - 1 : i - 1) : (i + 1) % tabs.Count;
                        SetFocusCore(tabs[n].Handle);
                    }
                    return true;
                }
            }
        }
        DispatchCore(m, wide);
        return true;
    }

    public static bool EndDialogCore(uint hDlg, uint result)
    {
        var w = Win(hDlg);
        if (w == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        if (Ui.Dialogs.TryGetValue(hDlg, out var st))
        {
            st.Ended = true;
            st.Result = result;
        }
        ShowWindowCore(w, SW_HIDE);
        return true;
    }
}
