using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: window longs, properties and text.</content>
public static partial class User32
{
    public static uint GetLong(Window w, int index)
    {
        if (index >= 0)
        {
            if (index + 4 > w.Extra.Length)
            {
                return Fail(1413); // ERROR_INVALID_INDEX
            }

            return BitConverter.ToUInt32(w.Extra, index);
        }

        return index switch
        {
            GWL_WNDPROC => w.WndProc,
            GWL_HINSTANCE => w.Instance,
            GWL_HWNDPARENT => w.IsChildWindow ? w.Parent!.Handle : w.Owner,
            GWL_ID => w.Id,
            GWL_STYLE => w.Style,
            GWL_EXSTYLE => w.ExStyle,
            GWL_USERDATA => w.UserData,
            _ => Fail(1413),
        };
    }

    public static uint SetLong(Window w, int index, uint value, bool wide)
    {
        uint old = GetLong(w, index);
        if (index >= 0)
        {
            if (index + 4 > w.Extra.Length)
            {
                return Fail(1413);
            }

            BitConverter.TryWriteBytes(w.Extra.AsSpan(index), value);
            return old;
        }

        switch (index)
        {
            case GWL_WNDPROC: w.WndProc = value; w.Wide = wide; break;
            case GWL_HINSTANCE: w.Instance = value; break;
            case GWL_HWNDPARENT:
                if (!w.IsChildWindow)
                {
                    w.Owner = value;
                }

                break;
            case GWL_ID: w.Id = value; break;
            case GWL_STYLE:
                bool vis = w.Visible;
                w.Style = value;
                if (vis != w.Visible)
                {
                    if (w.Visible)
                    {
                        Invalidate(w, null, true);
                    }
                }

                EnsureSurface(w);
                break;
            case GWL_EXSTYLE: w.ExStyle = value; EnsureSurface(w); break;
            case GWL_USERDATA: w.UserData = value; break;
            default: return Fail(1413);
        }

        E.LastError = 0;
        return old;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Reads a named value attached to a window.</summary>
    [Export]
    public static uint GetPropA(uint hwnd, uint name) => Win(hwnd) is { } w && w.Props.TryGetValue((name >> 16) == 0 ? "#" + name : ReadText(name, false), out uint v) ? v : 0;

    /// <summary>Reads a named value attached to a window.</summary>
    [Export]
    public static uint GetPropW(uint hwnd, uint name) => Win(hwnd) is { } w && w.Props.TryGetValue((name >> 16) == 0 ? "#" + name : ReadText(name, true), out uint v) ? v : 0;

    /// <summary>Reads a window value (GWL_* or window extra bytes).</summary>
    [Export]
    public static uint GetWindowLongA(uint hwnd, int index) => Win(hwnd) is { } w ? GetLong(w, index) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Reads a window value (GWL_* or window extra bytes).</summary>
    [Export]
    public static uint GetWindowLongW(uint hwnd, int index) => Win(hwnd) is { } w ? GetLong(w, index) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Copies the title or text of a window (WM_GETTEXT).</summary>
    [Export]
    public static int GetWindowTextA(uint hwnd, uint buf, int max)
    {
        var w = Win(hwnd);
        if (w == null || max <= 0)
        {
            return 0;
        }

        return (int)Send(w, WM_GETTEXT, (uint)max, buf, false);
    }

    /// <summary>Returns the length of a window's text (WM_GETTEXTLENGTH).</summary>
    [Export]
    public static int GetWindowTextLengthA(uint hwnd) => Win(hwnd) is { } w ? (int)Send(w, WM_GETTEXTLENGTH, 0, 0, false) : 0;

    /// <summary>Returns the length of a window's text (WM_GETTEXTLENGTH).</summary>
    [Export]
    public static int GetWindowTextLengthW(uint hwnd) => Win(hwnd) is { } w ? (int)Send(w, WM_GETTEXTLENGTH, 0, 0, true) : 0;

    /// <summary>Copies the title or text of a window (WM_GETTEXT).</summary>
    [Export]
    public static int GetWindowTextW(uint hwnd, uint buf, int max)
    {
        var w = Win(hwnd);
        if (w == null || max <= 0)
        {
            return 0;
        }

        return (int)Send(w, WM_GETTEXT, (uint)max, buf, true);
    }

    /// <summary>Reads a 16-bit value from the window extra bytes.</summary>
    [Export]
    public static uint GetWindowWord(uint hwnd, int index) => Win(hwnd) is { } w ? (index >= 0 && index + 2 <= w.Extra.Length ? BitConverter.ToUInt16(w.Extra, index) : GetLong(w, index) & 0xFFFF) : 0;

    /// <summary>Copies a window's text without sending a message.</summary>
    [Export]
    public static int InternalGetWindowTextA(uint hwnd, uint buf, int max) => Win(hwnd) is { } w && max > 0 ? WriteText(buf, w.Text, (uint)max, false) : 0;

    /// <summary>Copies a window's text without sending a message.</summary>
    [Export]
    public static int InternalGetWindowTextW(uint hwnd, uint buf, int max) => Win(hwnd) is { } w && max > 0 ? WriteText(buf, w.Text, (uint)max, true) : 0;

    /// <summary>Removes a named value from a window and returns it.</summary>
    [Export]
    public static uint RemovePropA(uint hwnd, uint name) => Win(hwnd) is { } w && w.Props.Remove((name >> 16) == 0 ? "#" + name : ReadText(name, false), out uint v) ? v : 0;

    /// <summary>Removes a named value from a window and returns it.</summary>
    [Export]
    public static uint RemovePropW(uint hwnd, uint name) => Win(hwnd) is { } w && w.Props.Remove((name >> 16) == 0 ? "#" + name : ReadText(name, true), out uint v) ? v : 0;

    /// <summary>Attaches a named value to a window.</summary>
    [Export]
    public static bool SetPropA(uint hwnd, uint name, uint value)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        w.Props[(name >> 16) == 0 ? "#" + name : ReadText(name, false)] = value;
        return true;
    }

    /// <summary>Attaches a named value to a window.</summary>
    [Export]
    public static bool SetPropW(uint hwnd, uint name, uint value)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        w.Props[(name >> 16) == 0 ? "#" + name : ReadText(name, true)] = value;
        return true;
    }

    /// <summary>Changes a window value (GWL_* or window extra bytes). Setting GWL_WNDPROC subclasses the window.</summary>
    [Export]
    public static uint SetWindowLongA(uint hwnd, int index, uint value) => Win(hwnd) is { } w ? SetLong(w, index, value, false) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Changes a window value (GWL_* or window extra bytes). Setting GWL_WNDPROC subclasses the window.</summary>
    [Export]
    public static uint SetWindowLongW(uint hwnd, int index, uint value) => Win(hwnd) is { } w ? SetLong(w, index, value, true) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Sets the title or text of a window (WM_SETTEXT).</summary>
    [Export]
    public static bool SetWindowTextA(uint hwnd, uint text) => Win(hwnd) is { } w ? Send(w, WM_SETTEXT, 0, text, false) != 0 : FailB(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Sets the title or text of a window (WM_SETTEXT).</summary>
    [Export]
    public static bool SetWindowTextW(uint hwnd, uint text) => Win(hwnd) is { } w ? Send(w, WM_SETTEXT, 0, text, true) != 0 : FailB(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Changes a 16-bit value in the window extra bytes.</summary>
    [Export]
    public static uint SetWindowWord(uint hwnd, int index, uint value)
    {
        var w = Win(hwnd);
        if (w == null || index < 0 || index + 2 > w.Extra.Length)
        {
            return Fail(1413);
        }

        uint old = BitConverter.ToUInt16(w.Extra, index);
        BitConverter.TryWriteBytes(w.Extra.AsSpan(index), (ushort)value);
        return old;
    }
}
