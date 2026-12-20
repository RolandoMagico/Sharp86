using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: controls in dialogs.</content>
public static partial class User32
{
    /// <summary>Sets the check state of a button control.</summary>
    [Export]
    public static bool CheckDlgButton(uint hDlg, int id, uint check) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c && Send(c, BM_SETCHECK, check, 0) == 0;

    /// <summary>Checks one radio button of a group and unchecks the others.</summary>
    [Export]
    public static bool CheckRadioButton(uint hDlg, int first, int last, int check)
    {
        var d = Win(hDlg);
        if (d == null)
        {
            return false;
        }

        foreach (var c in d.Children.Where(c => (int)c.Id >= first && (int)c.Id <= last))
        {
            Send(c, BM_SETCHECK, (int)c.Id == check ? 1u : 0u, 0);
        }

        return true;
    }

    /// <summary>Returns the control ID of a child window.</summary>
    [Export]
    public static int GetDlgCtrlID(uint hwnd) => Win(hwnd) is { } w ? (int)w.Id : 0;

    /// <summary>Returns the child window with the given control ID.</summary>
    [Export]
    public static uint GetDlgItem(uint hDlg, int id) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id)?.Handle ?? Fail(1421);

    /// <summary>Reads the text of a dialog control as a number.</summary>
    [Export]
    public static uint GetDlgItemInt(uint hDlg, int id, uint pTranslated, bool signed)
    {
        var c = Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id);
        bool ok = false;
        uint v = 0;
        if (c != null)
        {
            string t = c.Text.Trim();
            if (signed && int.TryParse(t, out int i))
            {
                v = (uint)i;
                ok = true;
            }
            else if (!signed && uint.TryParse(t, out uint u))
            {
                v = u;
                ok = true;
            }
        }

        if (pTranslated != 0)
        {
            M.Write32(pTranslated, ok ? 1u : 0u);
        }

        return v;
    }

    /// <summary>Copies the text of a dialog control.</summary>
    [Export]
    public static uint GetDlgItemTextA(uint hDlg, int id, uint buf, int max) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, WM_GETTEXT, (uint)Math.Max(0, max), buf, false) : Fail(1421);

    /// <summary>Copies the text of a dialog control.</summary>
    [Export]
    public static uint GetDlgItemTextW(uint hDlg, int id, uint buf, int max) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, WM_GETTEXT, (uint)Math.Max(0, max), buf, true) : Fail(1421);

    /// <summary>Returns the next (or previous) control of a group.</summary>
    [Export]
    public static uint GetNextDlgGroupItem(uint hDlg, uint ctl, bool previous)
    {
        var d = Win(hDlg);
        if (d == null || d.Children.Count == 0)
        {
            return 0;
        }

        int i = d.Children.FindIndex(c => c.Handle == ctl);
        int n = i < 0 ? 0 : (i + (previous ? d.Children.Count - 1 : 1)) % d.Children.Count;
        return d.Children[n].Handle;
    }

    /// <summary>Returns the next (or previous) control with WS_TABSTOP.</summary>
    [Export]
    public static uint GetNextDlgTabItem(uint hDlg, uint ctl, bool previous)
    {
        var d = Win(hDlg);
        if (d == null)
        {
            return 0;
        }

        var tabs = d.Children.Where(c => (c.Style & 0x10000) != 0 && c.Visible && (c.Style & WS_DISABLED) == 0).ToList();
        if (tabs.Count == 0)
        {
            return 0;
        }

        int i = tabs.FindIndex(c => c.Handle == ctl);
        int n = i < 0 ? (previous ? tabs.Count - 1 : 0) : (i + (previous ? tabs.Count - 1 : 1)) % tabs.Count;
        return tabs[n].Handle;
    }

    /// <summary>Returns the check state of a button control.</summary>
    [Export]
    public static uint IsDlgButtonChecked(uint hDlg, int id) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, BM_GETCHECK, 0, 0) : 0;

    /// <summary>Sends a message to a dialog control.</summary>
    [Export]
    public static uint SendDlgItemMessageA(uint hDlg, int id, uint msg, uint wp, uint lp) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, msg, wp, lp, false) : 0;

    /// <summary>Sends a message to a dialog control.</summary>
    [Export]
    public static uint SendDlgItemMessageW(uint hDlg, int id, uint msg, uint wp, uint lp) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, msg, wp, lp, true) : 0;

    /// <summary>Sets the text of a dialog control to a number.</summary>
    [Export]
    public static bool SetDlgItemInt(uint hDlg, int id, uint value, bool signed)
    {
        var c = Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id);
        if (c == null)
        {
            return FailB(1421);
        }

        uint p = AllocText(signed ? ((int)value).ToString() : value.ToString(), false);
        Send(c, WM_SETTEXT, 0, p, false);
        E.ProcessHeap.Free(p);
        return true;
    }

    /// <summary>Sets the text of a dialog control.</summary>
    [Export]
    public static bool SetDlgItemTextA(uint hDlg, int id, uint text) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, WM_SETTEXT, 0, text, false) != 0 : FailB(1421);

    /// <summary>Sets the text of a dialog control.</summary>
    [Export]
    public static bool SetDlgItemTextW(uint hDlg, int id, uint text) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, WM_SETTEXT, 0, text, true) != 0 : FailB(1421);
}
