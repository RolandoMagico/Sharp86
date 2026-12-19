using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>
/// user32.dll: dialog boxes: control creation, DefDlgProc and the modal loop.
/// In a headless run nobody can press a button, so a modal dialog that waits for input gets WM_CLOSE
/// (which DefDlgProc turns into IDCANCEL); if it still does not end, it is ended with IDCANCEL.
/// </content>
public static partial class User32
{
    public const int DWL_MSGRESULT = 0;
    public const int DWL_DLGPROC = 4;
    public const int DWL_USER = 8;
    public const int DLGWINDOWEXTRA = 30;

    /// <summary>Creates a dialog from a template in memory (CreateDialogIndirectParam, DialogBoxIndirectParam).</summary>
    public static uint CreateDialogCore(uint hInst, uint template, uint hOwner, uint dlgProc, uint param, bool wide, bool modal)
    {
        var t = ParseTemplate(template);
        var ui = Ui;
        uint style = t.Style & ~WS_VISIBLE;
        if ((style & DS_MODALFRAME) != 0)
        {
            t.ExStyle |= WS_EX_DLGMODALFRAME;
        }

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
            x = ox + ((ow - ww) / 2);
            y = oy + ((oh - wh) / 2);
        }
        else if (!child && owner != null)
        {
            var (cx0, cy0) = ClientOrigin(owner);
            x += cx0;
            y += cy0;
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
                if (w.Extra.Length < DLGWINDOWEXTRA)
                {
                    Array.Resize(ref w.Extra, DLGWINDOWEXTRA);
                }

                BitConverter.TryWriteBytes(w.Extra.AsSpan(DWL_DLGPROC), dlgProc);
                ui.Dialogs[w.Handle] = state;
            });
        }
        finally
        {
            if (cls >> 16 != 0)
            {
                E.ProcessHeap.Free(cls);
            }

            E.ProcessHeap.Free(title);
        }

        if (hDlg == 0)
        {
            return 0;
        }

        var dlg = Win(hDlg)!;
        uint font = Gdi32.State.Stock[Gdi32.DEFAULT_GUI_FONT];
        dlg.Font = font;
        Trace($"dialog \"{t.Title}\" 0x{hDlg:X}: {t.Items.Count} controls, {cw}x{ch}");

        foreach (var it in t.Items)
        {
            uint c = AllocText(it.Class, true), tx = AllocText(it.Title, true);
            uint h = CreateWindowCore(
                it.ExStyle | WS_EX_NOPARENTNOTIFY,
                c,
                tx,
                it.Style | WS_CHILD,
                DluX(it.X),
                DluY(it.Y),
                DluX(it.Cx),
                DluY(it.Cy),
                hDlg,
                it.Id,
                hInst,
                it.CreationData,
                true);
            E.ProcessHeap.Free(c);
            E.ProcessHeap.Free(tx);
            if (h == 0)
            {
                Trace($"  control class \"{it.Class}\" could not be created");
                continue;
            }

            if (Win(h) is { } cw2)
            {
                Send(cw2, WM_SETFONT, font, 0);
            }

            if (dlg.Destroyed)
            {
                return 0;
            }
        }

        var firstTab = dlg.Children.FirstOrDefault(c => (c.Style & 0x10000) != 0 && (c.Style & WS_DISABLED) == 0); // WS_TABSTOP
        if (Send(dlg, WM_INITDIALOG, firstTab?.Handle ?? 0, param) != 0 && firstTab != null && !dlg.Destroyed)
        {
            SetFocusCore(firstTab.Handle);
        }

        if (dlg.Destroyed)
        {
            return 0;
        }

        if (!state.Ended && ((t.Style & WS_VISIBLE) != 0 || modal))
        {
            ShowWindowCore(dlg, SW_SHOW);
        }

        return hDlg;
    }

    /// <summary>Runs the modal loop of a dialog until EndDialog; returns its result.</summary>
    public static uint RunModal(uint hDlg)
    {
        var ui = Ui;
        var dlg = Win(hDlg);
        if (dlg == null || !ui.Dialogs.TryGetValue(hDlg, out var state))
        {
            return 0xFFFFFFFF;
        }

        var owner = Win(dlg.Owner);
        bool ownerWasEnabled = owner != null && (owner.Style & WS_DISABLED) == 0;
        if (ownerWasEnabled)
        {
            owner!.Style |= WS_DISABLED;
        }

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
            if (m.Message == WM_QUIT)
            {
                ui.QuitPosted = true;
                ui.QuitCode = m.WParam;
                break;
            }

            if (HasHooks(WH_GETMESSAGE) || HasHooks(WH_MSGFILTER) || HasHooks(WH_SYSMSGFILTER))
            {
                uint pMsg = E.ProcessHeap.Alloc(28);
                WriteMsg(pMsg, m);
                GetMessageHook(pMsg, true);
                bool filtered = MsgFilter(pMsg, MSGF_DIALOGBOX);
                m = ReadMsg(pMsg);
                E.ProcessHeap.Free(pMsg);
                if (filtered)
                {
                    continue;
                }
            }

            if (!DialogMessageCore(hDlg, m, dlg.Wide))
            {
                DispatchCore(m, dlg.Wide);
            }
        }

        uint result = state.Ended ? state.Result : 0;
        if (owner != null && ownerWasEnabled)
        {
            owner.Style &= ~WS_DISABLED;
        }

        if (!dlg.Destroyed)
        {
            DestroyWindowCore(dlg);
        }

        if (owner != null && !owner.Destroyed)
        {
            Activate(owner);
        }

        Trace($"dialog 0x{hDlg:X} ended: {result}");
        return result;
    }

    public static uint DialogBoxCore(uint hInst, uint template, uint hOwner, uint dlgProc, uint param, bool wide)
    {
        uint hDlg = CreateDialogCore(hInst, template, hOwner, dlgProc, param, wide, modal: true);
        if (hDlg == 0)
        {
            return 0xFFFFFFFF;
        }

        return RunModal(hDlg);
    }

    /// <summary>Default dialog procedure: calls the DLGPROC and handles what it leaves to the dialog manager.</summary>
    public static uint DefDlgProcCore(uint hwnd, uint msg, uint wp, uint lp, bool wide)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return 0;
        }

        uint dlgProc = w.Extra.Length >= DLGWINDOWEXTRA ? BitConverter.ToUInt32(w.Extra, DWL_DLGPROC) : 0;
        if (dlgProc != 0)
        {
            BitConverter.TryWriteBytes(w.Extra.AsSpan(DWL_MSGRESULT), 0u);
            uint r = E.CallGuest(dlgProc, hwnd, msg, wp, lp);
            if (w.Destroyed)
            {
                return r;
            }

            if (r != 0)
            {
                if (msg is (>= WM_CTLCOLORMSGBOX and <= WM_CTLCOLORSTATIC) or WM_INITDIALOG or 0x39 or 0x2E or 0x2F or 0x37)
                {
                    return r;
                }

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
        if (dlg == null || target == null || (target != dlg && !IsDescendant(target, hDlg)))
        {
            return false;
        }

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
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        if (Ui.Dialogs.TryGetValue(hDlg, out var st))
        {
            st.Ended = true;
            st.Result = result;
        }

        ShowWindowCore(w, SW_HIDE);
        return true;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Creates a modeless dialog from a template in memory.</summary>
    [Export]
    public static uint CreateDialogIndirectParamA(uint hInstance, uint template, uint owner, uint dlgProc, uint param) => CreateDialogCore(hInstance, template, owner, dlgProc, param, false, modal: false);

    /// <summary>Creates a modeless dialog from a template in memory.</summary>
    [Export]
    public static uint CreateDialogIndirectParamW(uint hInstance, uint template, uint owner, uint dlgProc, uint param) => CreateDialogCore(hInstance, template, owner, dlgProc, param, true, modal: false);

    /// <summary>Creates a modeless dialog from a resource.</summary>
    [Export]
    public static uint CreateDialogParamA(uint hInstance, uint name, uint owner, uint dlgProc, uint param)
    {
        uint t = DialogTemplate(hInstance, name, false);
        return t == 0 ? 0 : CreateDialogCore(hInstance, t, owner, dlgProc, param, false, modal: false);
    }

    /// <summary>Creates a modeless dialog from a resource.</summary>
    [Export]
    public static uint CreateDialogParamW(uint hInstance, uint name, uint owner, uint dlgProc, uint param)
    {
        uint t = DialogTemplate(hInstance, name, true);
        return t == 0 ? 0 : CreateDialogCore(hInstance, t, owner, dlgProc, param, true, modal: false);
    }

    /// <summary>Default window procedure of dialogs: calls the DLGPROC and implements the dialog behaviour.</summary>
    [Export]
    public static uint DefDlgProcA(uint hDlg, uint msg, uint wp, uint lp) => DefDlgProcCore(hDlg, msg, wp, lp, false);

    /// <summary>Default window procedure of dialogs: calls the DLGPROC and implements the dialog behaviour.</summary>
    [Export]
    public static uint DefDlgProcW(uint hDlg, uint msg, uint wp, uint lp) => DefDlgProcCore(hDlg, msg, wp, lp, true);

    /// <summary>Shows a modal dialog from a template in memory.</summary>
    [Export]
    public static int DialogBoxIndirectParamA(uint hInstance, uint template, uint owner, uint dlgProc, uint param) => (int)DialogBoxCore(hInstance, template, owner, dlgProc, param, false);

    /// <summary>Shows a modal dialog from a template in memory.</summary>
    [Export]
    public static int DialogBoxIndirectParamW(uint hInstance, uint template, uint owner, uint dlgProc, uint param) => (int)DialogBoxCore(hInstance, template, owner, dlgProc, param, true);

    /// <summary>Shows a modal dialog from a resource and returns the value passed to EndDialog.</summary>
    [Export]
    public static int DialogBoxParamA(uint hInstance, uint name, uint owner, uint dlgProc, uint param)
    {
        uint t = DialogTemplate(hInstance, name, false);
        return t == 0 ? -1 : (int)DialogBoxCore(hInstance, t, owner, dlgProc, param, false);
    }

    /// <summary>Shows a modal dialog from a resource and returns the value passed to EndDialog.</summary>
    [Export]
    public static int DialogBoxParamW(uint hInstance, uint name, uint owner, uint dlgProc, uint param)
    {
        uint t = DialogTemplate(hInstance, name, true);
        return t == 0 ? -1 : (int)DialogBoxCore(hInstance, t, owner, dlgProc, param, true);
    }

    /// <summary>Ends a modal dialog (the modal loop returns the result).</summary>
    [Export]
    public static bool EndDialog(uint hDlg, int result) => EndDialogCore(hDlg, (uint)result);

    /// <summary>Handles keyboard navigation for a dialog (Enter, Escape, Tab) and dispatches its other messages.</summary>
    [Export]
    public static bool IsDialogMessageA(uint hDlg, uint pMsg) => pMsg != 0 && DialogMessageCore(hDlg, ReadMsg(pMsg), false);

    /// <summary>Handles keyboard navigation for a dialog (Enter, Escape, Tab) and dispatches its other messages.</summary>
    [Export]
    public static bool IsDialogMessageW(uint hDlg, uint pMsg) => pMsg != 0 && DialogMessageCore(hDlg, ReadMsg(pMsg), true);

    public sealed class DialogState
    {
        public bool Modal;
        public bool Ended;
        public uint Result;
        public bool AutoClosed;
    }
}
