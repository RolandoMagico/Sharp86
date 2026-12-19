using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: window classes.</content>
public static partial class User32
{
    public const int GCL_MENUNAME = -8;
    public const int GCL_HBRBACKGROUND = -10;
    public const int GCL_HCURSOR = -12;
    public const int GCL_HICON = -14;
    public const int GCL_HMODULE = -16;
    public const int GCL_CBWNDEXTRA = -18;
    public const int GCL_CBCLSEXTRA = -20;
    public const int GCL_WNDPROC = -24;
    public const int GCL_STYLE = -26;
    public const int GCW_ATOM = -32;
    public const int GCL_HICONSM = -34;

    public static WndClass? FindClass(uint namePtr, bool wide)
    {
        if (namePtr == 0)
        {
            return null;
        }

        if ((namePtr >> 16) == 0)
        {
            return Ui.Classes.Values.FirstOrDefault(c => c.Atom == (ushort)namePtr);
        }

        return Ui.Classes.GetValueOrDefault(wide ? U(namePtr) : A(namePtr));
    }

    public static uint GetClassLongCore(WndClass c, int index)
    {
        if (index >= 0)
        {
            return index + 4 <= c.Extra.Length ? BitConverter.ToUInt32(c.Extra, index) : Fail(1413);
        }

        return index switch
        {
            GCL_MENUNAME => c.MenuName,
            GCL_HBRBACKGROUND => c.Background,
            GCL_HCURSOR => c.Cursor,
            GCL_HICON => c.Icon,
            GCL_HMODULE => c.Instance,
            GCL_CBWNDEXTRA => (uint)c.WndExtra,
            GCL_CBCLSEXTRA => (uint)c.ClsExtra,
            GCL_WNDPROC => c.WndProc,
            GCL_STYLE => c.Style,
            GCW_ATOM => c.Atom,
            GCL_HICONSM => c.IconSm,
            _ => Fail(1413),
        };
    }

    public static uint SetClassLongCore(WndClass c, int index, uint v)
    {
        uint old = GetClassLongCore(c, index);
        if (index >= 0)
        {
            if (index + 4 > c.Extra.Length)
            {
                return Fail(1413);
            }

            BitConverter.TryWriteBytes(c.Extra.AsSpan(index), v);
            return old;
        }

        switch (index)
        {
            case GCL_MENUNAME: c.MenuName = v; break;
            case GCL_HBRBACKGROUND: c.Background = v; break;
            case GCL_HCURSOR: c.Cursor = v; break;
            case GCL_HICON: c.Icon = v; break;
            case GCL_HMODULE: c.Instance = v; break;
            case GCL_WNDPROC: c.WndProc = v; break;
            case GCL_STYLE: c.Style = v; break;
            case GCL_HICONSM: c.IconSm = v; break;
            default: return Fail(1413);
        }

        return old;
    }

    // ------------------------------------------------------------------ class registration

    /// <summary>
    /// Common part of RegisterClass(Ex)A/W. <paramref name="p"/> points to the WNDCLASS fields starting at
    /// "style"; <paramref name="ex"/> adds hIconSm at the end.
    /// WNDCLASS: style, lpfnWndProc, cbClsExtra, cbWndExtra, hInstance, hIcon, hCursor, hbrBackground, lpszMenuName, lpszClassName.
    /// </summary>
    public static ushort RegisterClassCore(uint p, bool ex, bool wide)
    {
        var ui = Ui;
        uint namePtr = M.Read32(p + 36);
        string name = (namePtr >> 16) == 0 ? "#" + namePtr : ReadText(namePtr, wide);
        if (ui.Classes.TryGetValue(name, out var existing) && !existing.System)
        {
            E.LastError = ERROR_CLASS_ALREADY_EXISTS;
            return 0;
        }

        var c = new WndClass
        {
            Name = name,
            Atom = ui.NextAtom++,
            Style = M.Read32(p),
            WndProc = M.Read32(p + 4),
            ClsExtra = Math.Clamp((int)M.Read32(p + 8), 0, 40),
            WndExtra = Math.Clamp((int)M.Read32(p + 12), 0, 40),
            Instance = M.Read32(p + 16),
            Icon = M.Read32(p + 20),
            Cursor = M.Read32(p + 24),
            Background = M.Read32(p + 28),
            MenuName = M.Read32(p + 32),
            IconSm = ex ? M.Read32(p + 40) : 0,
            Wide = wide,
        };
        c.Extra = new byte[c.ClsExtra];
        if (c.MenuName >> 16 != 0)
        {
            // keep a private copy of the menu name: the guest string may be on the stack
            c.MenuName = AllocText(ReadText(c.MenuName, wide), wide);
        }

        ui.Classes[name] = c;
        Trace($"RegisterClass(\"{name}\", proc=0x{c.WndProc:X8}) -> 0x{c.Atom:X4}");
        return c.Atom;
    }

    /// <summary>Common part of GetClassInfo(Ex)A/W: fills WNDCLASS fields starting at "style".</summary>
    public static bool GetClassInfoCore(uint className, uint p, bool ex, bool wide)
    {
        var c = FindClass(className, wide);
        if (c == null)
        {
            return FailB(ERROR_CLASS_DOES_NOT_EXIST);
        }

        uint[] f = [c.Style, c.WndProc, (uint)c.ClsExtra, (uint)c.WndExtra, c.Instance, c.Icon, c.Cursor, c.Background, c.MenuName, className];
        for (int i = 0; i < f.Length; i++)
        {
            M.Write32(p + ((uint)i * 4), f[i]);
        }

        if (ex)
        {
            M.Write32(p + 40, c.IconSm);
        }

        return true;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Returns the WNDCLASS of a registered class.</summary>
    [Export]
    public static bool GetClassInfoA(uint hInstance, uint name, uint wc) => GetClassInfoCore(name, wc, false, false);

    /// <summary>Returns the WNDCLASSEX of a registered class.</summary>
    [Export]
    public static bool GetClassInfoExA(uint hInstance, uint name, uint wc) => GetClassInfoCore(name, wc + 4, true, false);

    /// <summary>Returns the WNDCLASSEX of a registered class.</summary>
    [Export]
    public static bool GetClassInfoExW(uint hInstance, uint name, uint wc) => GetClassInfoCore(name, wc + 4, true, true);

    /// <summary>Returns the WNDCLASS of a registered class.</summary>
    [Export]
    public static bool GetClassInfoW(uint hInstance, uint name, uint wc) => GetClassInfoCore(name, wc, false, true);

    /// <summary>Reads a value of a window's class (GCL_*, or class extra bytes).</summary>
    [Export]
    public static uint GetClassLongA(uint hwnd, int index) => Win(hwnd) is { } w ? GetClassLongCore(w.Class, index) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Reads a value of a window's class (GCL_*, or class extra bytes).</summary>
    [Export]
    public static uint GetClassLongW(uint hwnd, int index) => Win(hwnd) is { } w ? GetClassLongCore(w.Class, index) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Copies the class name of a window.</summary>
    [Export]
    public static int GetClassNameA(uint hwnd, uint buf, int max) => Win(hwnd) is { } w ? WriteText(buf, w.Class.Name, (uint)Math.Max(0, max), false) : (int)Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Copies the class name of a window.</summary>
    [Export]
    public static int GetClassNameW(uint hwnd, uint buf, int max) => Win(hwnd) is { } w ? WriteText(buf, w.Class.Name, (uint)Math.Max(0, max), true) : (int)Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Reads a 16-bit value of a window's class (GCW_ATOM or class extra bytes).</summary>
    [Export]
    public static uint GetClassWord(uint hwnd, int index) => Win(hwnd) is { } w ? GetClassLongCore(w.Class, index) & 0xFFFF : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Registers a window class (WNDCLASS). Returns the class atom.</summary>
    [Export]
    public static uint RegisterClassA(uint wc) => RegisterClassCore(wc, false, false);

    /// <summary>Registers a window class (WNDCLASSEX, with small icon). Returns the class atom.</summary>
    [Export]
    public static uint RegisterClassExA(uint wc) => RegisterClassCore(wc + 4, true, false);

    /// <summary>Registers a window class (WNDCLASSEX, with small icon). Returns the class atom.</summary>
    [Export]
    public static uint RegisterClassExW(uint wc) => RegisterClassCore(wc + 4, true, true);

    /// <summary>Registers a window class (WNDCLASS). Returns the class atom.</summary>
    [Export]
    public static uint RegisterClassW(uint wc) => RegisterClassCore(wc, false, true);

    /// <summary>Changes a value of a window's class (GCL_*, or class extra bytes).</summary>
    [Export]
    public static uint SetClassLongA(uint hwnd, int index, uint value) => Win(hwnd) is { } w ? SetClassLongCore(w.Class, index, value) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Changes a value of a window's class (GCL_*, or class extra bytes).</summary>
    [Export]
    public static uint SetClassLongW(uint hwnd, int index, uint value) => Win(hwnd) is { } w ? SetClassLongCore(w.Class, index, value) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Changes a 16-bit value in the class extra bytes.</summary>
    [Export]
    public static uint SetClassWord(uint hwnd, int index, uint value)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return Fail(ERROR_INVALID_WINDOW_HANDLE);
        }

        if (index < 0 || index + 2 > w.Class.Extra.Length)
        {
            return Fail(1413);
        }

        uint old = BitConverter.ToUInt16(w.Class.Extra, index);
        BitConverter.TryWriteBytes(w.Class.Extra.AsSpan(index), (ushort)value);
        return old;
    }

    /// <summary>Unregisters a window class that has no windows left.</summary>
    [Export]
    public static bool UnregisterClassA(uint name, uint hInstance)
    {
        var c = FindClass(name, false);
        if (c == null || c.System)
        {
            return FailB(ERROR_CLASS_DOES_NOT_EXIST);
        }

        if (AllWindows().Any(w => w.Class == c))
        {
            return FailB(1412); // ERROR_CLASS_HAS_WINDOWS
        }

        Ui.Classes.Remove(c.Name);
        return true;
    }

    /// <summary>Unregisters a window class that has no windows left.</summary>
    [Export]
    public static bool UnregisterClassW(uint name, uint hInstance)
    {
        var c = FindClass(name, true);
        if (c == null || c.System)
        {
            return FailB(ERROR_CLASS_DOES_NOT_EXIST);
        }

        if (AllWindows().Any(w => w.Class == c))
        {
            return FailB(1412); // ERROR_CLASS_HAS_WINDOWS
        }

        Ui.Classes.Remove(c.Name);
        return true;
    }
}
