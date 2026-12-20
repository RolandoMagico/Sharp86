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

    /// <summary>GetPropA, GetPropW: reads a named value attached to a window.</summary>
    [ExportAnsiAndWide]
    public static uint GetProp(uint hwnd, uint name, bool wide) => Win(hwnd) is { } w && w.Props.TryGetValue((name >> 16) == 0 ? "#" + name : ReadText(name, wide), out uint v) ? v : 0;

    /// <summary>GetWindowLongA, GetWindowLongW: reads a window value (GWL_* or window extra bytes).</summary>
    [ExportAnsiAndWide]
    public static uint GetWindowLong(uint hwnd, int index) => Win(hwnd) is { } w ? GetLong(w, index) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>GetWindowTextA, GetWindowTextW: copies the title or text of a window (WM_GETTEXT).</summary>
    [ExportAnsiAndWide]
    public static int GetWindowText(uint hwnd, uint buf, int max, bool wide)
    {
        var w = Win(hwnd);
        if (w == null || max <= 0)
        {
            return 0;
        }

        return (int)Send(w, WM_GETTEXT, (uint)max, buf, wide);
    }

    /// <summary>GetWindowTextLengthA, GetWindowTextLengthW: returns the length of a window's text (WM_GETTEXTLENGTH).</summary>
    [ExportAnsiAndWide]
    public static int GetWindowTextLength(uint hwnd, bool wide) => Win(hwnd) is { } w ? (int)Send(w, WM_GETTEXTLENGTH, 0, 0, wide) : 0;

    /// <summary>Reads a 16-bit value from the window extra bytes.</summary>
    [Export]
    public static uint GetWindowWord(uint hwnd, int index) => Win(hwnd) is { } w ? (index >= 0 && index + 2 <= w.Extra.Length ? BitConverter.ToUInt16(w.Extra, index) : GetLong(w, index) & 0xFFFF) : 0;

    /// <summary>InternalGetWindowTextA, InternalGetWindowTextW: copies a window's text without sending a message.</summary>
    [ExportAnsiAndWide]
    public static int InternalGetWindowText(uint hwnd, uint buf, int max, bool wide) => Win(hwnd) is { } w && max > 0 ? WriteText(buf, w.Text, (uint)max, wide) : 0;

    /// <summary>RemovePropA, RemovePropW: removes a named value from a window and returns it.</summary>
    [ExportAnsiAndWide]
    public static uint RemoveProp(uint hwnd, uint name, bool wide) => Win(hwnd) is { } w && w.Props.Remove((name >> 16) == 0 ? "#" + name : ReadText(name, wide), out uint v) ? v : 0;

    /// <summary>SetPropA, SetPropW: attaches a named value to a window.</summary>
    [ExportAnsiAndWide]
    public static bool SetProp(uint hwnd, uint name, uint value, bool wide)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        w.Props[(name >> 16) == 0 ? "#" + name : ReadText(name, wide)] = value;
        return true;
    }

    /// <summary>SetWindowLongA, SetWindowLongW: changes a window value (GWL_* or window extra bytes). Setting GWL_WNDPROC subclasses the window.</summary>
    [ExportAnsiAndWide]
    public static uint SetWindowLong(uint hwnd, int index, uint value, bool wide) => Win(hwnd) is { } w ? SetLong(w, index, value, wide) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>SetWindowTextA, SetWindowTextW: sets the title or text of a window (WM_SETTEXT).</summary>
    [ExportAnsiAndWide]
    public static bool SetWindowText(uint hwnd, uint text, bool wide) => Win(hwnd) is { } w ? Send(w, WM_SETTEXT, 0, text, wide) != 0 : FailB(ERROR_INVALID_WINDOW_HANDLE);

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
