using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: keyboard and mouse state.</content>
public static partial class User32
{
    public const int VK_LBUTTON = 1;
    public const int VK_RBUTTON = 2;
    public const int VK_MBUTTON = 4;
    public const int VK_BACK = 8;
    public const int VK_TAB = 9;
    public const int VK_RETURN = 13;
    public const int VK_SHIFT = 16;
    public const int VK_CONTROL = 17;
    public const int VK_MENU = 18;
    public const int VK_CAPITAL = 20;
    public const int VK_ESCAPE = 27;
    public const int VK_F4 = 115;
    public const int VK_F10 = 121;
    public const int VK_NUMLOCK = 144;
    public const int VK_SCROLL = 145;

    /// <summary>Key states as in GetKeyboardState: bit 0x80 = down, bit 0x01 = toggled.</summary>
    public static readonly byte[] KeyStates = new byte[256];

    /// <summary>Scan codes of the keys 0 to 9 on the numeric keypad.</summary>
    private static readonly int[] NumpadScanCodes = [0x52, 0x4F, 0x50, 0x51, 0x4B, 0x4C, 0x4D, 0x47, 0x48, 0x49];

    private static readonly bool[] PressedSinceQuery = new bool[256];

    public static bool IsDown(int vk) => (KeyStates[vk & 0xFF] & 0x80) != 0;

    public static int AsyncKeyState(int vk)
    {
        PumpInput();
        vk &= 0xFF;
        int r = (IsDown(vk) ? 0x8000 : 0) | (PressedSinceQuery[vk] ? 1 : 0);
        PressedSinceQuery[vk] = false;
        return (short)r;
    }

    public static int KeyStateOf(int vk) => (short)((IsDown(vk) ? 0x8000 : 0) | (KeyStates[vk & 0xFF] & 1));

    /// <summary>Set-1 scan codes of the common keys (US layout); bit 0x100 marks extended keys.</summary>
    public static int ScanCode(int vk) => vk switch
    {
        VK_ESCAPE => 0x01,
        >= '1' and <= '9' => 0x02 + vk - '1',
        '0' => 0x0B,
        0xBD => 0x0C,
        0xBB => 0x0D,
        VK_BACK => 0x0E,
        VK_TAB => 0x0F,
        'Q' => 0x10,
        'W' => 0x11,
        'E' => 0x12,
        'R' => 0x13,
        'T' => 0x14,
        'Y' => 0x15,
        'U' => 0x16,
        'I' => 0x17,
        'O' => 0x18,
        'P' => 0x19,
        0xDB => 0x1A,
        0xDD => 0x1B,
        VK_RETURN => 0x1C,
        VK_CONTROL or 0xA2 => 0x1D,
        'A' => 0x1E,
        'S' => 0x1F,
        'D' => 0x20,
        'F' => 0x21,
        'G' => 0x22,
        'H' => 0x23,
        'J' => 0x24,
        'K' => 0x25,
        'L' => 0x26,
        0xBA => 0x27,
        0xDE => 0x28,
        0xC0 => 0x29,
        VK_SHIFT or 0xA0 => 0x2A,
        0xDC => 0x2B,
        'Z' => 0x2C,
        'X' => 0x2D,
        'C' => 0x2E,
        'V' => 0x2F,
        'B' => 0x30,
        'N' => 0x31,
        'M' => 0x32,
        0xBC => 0x33,
        0xBE => 0x34,
        0xBF => 0x35,
        0xA1 => 0x36,
        0x6A => 0x37,
        VK_MENU or 0xA4 => 0x38,
        ' ' => 0x39,
        VK_CAPITAL => 0x3A,
        >= 0x70 and <= 0x79 => 0x3B + vk - 0x70,
        VK_NUMLOCK => 0x145,
        VK_SCROLL => 0x46,
        0x24 => 0x147,
        0x26 => 0x148,
        0x21 => 0x149,
        0x6D => 0x4A,
        0x25 => 0x14B,
        0x27 => 0x14D,
        0x6B => 0x4E,
        0x23 => 0x14F,
        0x28 => 0x150,
        0x22 => 0x151,
        0x2D => 0x152,
        0x2E => 0x153,
        0x7A => 0x57,
        0x7B => 0x58,
        0xA3 => 0x11D,
        0xA5 => 0x138,
        >= 0x60 and <= 0x69 => NumpadScanCodes[vk - 0x60],
        _ => 0,
    };

    /// <summary>VkKeyScan for the US keyboard layout: low byte virtual-key code, high byte shift state (1 = Shift).</summary>
    public static uint VkKeyScanCore(char c)
    {
        if (c is >= 'a' and <= 'z')
        {
            return (uint)char.ToUpperInvariant(c);
        }

        if (c is >= 'A' and <= 'Z')
        {
            return 0x100u | c;
        }

        if (c is >= '0' and <= '9')
        {
            return c;
        }

        const string shiftedDigits = ")!@#$%^&*(";
        int d = shiftedDigits.IndexOf(c);
        if (d >= 0)
        {
            return 0x100u | (uint)('0' + d);
        }

        return c switch
        {
            ' ' => 0x20,
            '\r' => 0x0D,
            '\n' => 0x20D,
            '\t' => 0x09,
            '\b' => 0x08,
            '\x1B' => 0x1B,
            ';' => 0xBA,
            ':' => 0x1BA,
            '=' => 0xBB,
            '+' => 0x1BB,
            ',' => 0xBC,
            '<' => 0x1BC,
            '-' => 0xBD,
            '_' => 0x1BD,
            '.' => 0xBE,
            '>' => 0x1BE,
            '/' => 0xBF,
            '?' => 0x1BF,
            '`' => 0xC0,
            '~' => 0x1C0,
            '[' => 0xDB,
            '{' => 0x1DB,
            '\\' => 0xDC,
            '|' => 0x1DC,
            ']' => 0xDD,
            '}' => 0x1DD,
            '\'' => 0xDE,
            '"' => 0x1DE,
            _ => 0xFFFF,
        };
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Blocks keyboard and mouse input.</summary>
    [Export]
    public static bool BlockInput(bool block) => true;

    /// <summary>Returns whether a key (or mouse button) is down right now (bit 15) and whether it was pressed since the last call (bit 0).</summary>
    [Export]
    public static int GetAsyncKeyState(int vk) => AsyncKeyState(vk);

    /// <summary>Returns the double-click time in milliseconds.</summary>
    [Export]
    public static uint GetDoubleClickTime() => 500;

    /// <summary>Returns the keyboard layout (US English).</summary>
    [Export]
    public static uint GetKeyboardLayout(uint thread) => 0x04090409;

    /// <summary>Returns the state of all keys (from the host window's input).</summary>
    [Export]
    public static bool GetKeyboardState(uint p)
    {
        M.Write(p, KeyStates);
        return true;
    }

    /// <summary>Returns the state of a key as of the last input message: bit 15 = down, bit 0 = toggled (Caps Lock, …).</summary>
    [Export]
    public static int GetKeyState(int vk) => KeyStateOf(vk);

    /// <summary>Synthesizes a keystroke (ignored headless).</summary>
    [Export]
    public static void keybd_event(uint vk, uint scan, uint flags, uint extra)
    {
    }

    /// <summary>Translates virtual-key codes and scan codes (US layout).</summary>
    [Export]
    public static uint MapVirtualKeyA(uint code, uint type)
    {
        switch (type)
        {
            case 0 or 4: return (uint)(ScanCode((int)code) & 0xFF);                     // MAPVK_VK_TO_VSC(_EX)
            case 1 or 3: // MAPVK_VSC_TO_VK(_EX)
                for (int vk = 1; vk < 256; vk++)
                {
                    if ((ScanCode(vk) & 0xFF) == code && vk is not (0xA0 or 0xA2 or 0xA4))
                    {
                        return (uint)vk;
                    }
                }

                return 0;
            case 2: return code is (>= 0x30 and <= 0x39) or (>= 0x41 and <= 0x5A) ? code : 0; // MAPVK_VK_TO_CHAR
            default: return 0;
        }
    }

    /// <summary>Translates virtual-key codes and scan codes (US layout).</summary>
    [Export]
    public static uint MapVirtualKeyW(uint code, uint type)
    {
        switch (type)
        {
            case 0 or 4: return (uint)(ScanCode((int)code) & 0xFF);                     // MAPVK_VK_TO_VSC(_EX)
            case 1 or 3: // MAPVK_VSC_TO_VK(_EX)
                for (int vk = 1; vk < 256; vk++)
                {
                    if ((ScanCode(vk) & 0xFF) == code && vk is not (0xA0 or 0xA2 or 0xA4))
                    {
                        return (uint)vk;
                    }
                }

                return 0;
            case 2: return code is (>= 0x30 and <= 0x39) or (>= 0x41 and <= 0x5A) ? code : 0; // MAPVK_VK_TO_CHAR
            default: return 0;
        }
    }

    /// <summary>Synthesizes mouse input (ignored headless).</summary>
    [Export]
    public static void mouse_event(uint flags, uint dx, uint dy, uint data, uint extra)
    {
    }

    /// <summary>Registers a system-wide hot key (it never fires: there is no keyboard input headless).</summary>
    [Export]
    public static bool RegisterHotKey(uint hwnd, int id, uint modifiers, uint vk) => true;

    /// <summary>Synthesizes input (ignored headless).</summary>
    [Export]
    public static uint SendInput(uint count, uint inputs, int size) => count;

    /// <summary>Sets the double-click time.</summary>
    [Export]
    public static bool SetDoubleClickTime(uint ms) => true;

    /// <summary>Sets the state of all keys.</summary>
    [Export]
    public static bool SetKeyboardState(uint p)
    {
        M.ReadBytes(p, 256).CopyTo(KeyStates, 0);
        return true;
    }

    /// <summary>Requests WM_MOUSELEAVE/WM_MOUSEHOVER (no mouse input headless).</summary>
    [Export]
    public static bool TrackMouseEvent(uint p) => true;

    /// <summary>Unregisters a hot key.</summary>
    [Export]
    public static bool UnregisterHotKey(uint hwnd, int id) => true;

    /// <summary>Translates a character into a virtual-key code and shift state (US keyboard layout).</summary>
    [Export]
    public static uint VkKeyScanA(uint ch) => VkKeyScanCore((char)ch);

    /// <summary>Translates a character into a virtual-key code and shift state (US keyboard layout).</summary>
    [Export]
    public static uint VkKeyScanExA(uint ch, uint layout) => VkKeyScanCore((char)ch);

    /// <summary>Translates a character into a virtual-key code and shift state (US keyboard layout).</summary>
    [Export]
    public static uint VkKeyScanExW(uint ch, uint layout) => VkKeyScanCore((char)ch);

    /// <summary>Translates a character into a virtual-key code and shift state (US keyboard layout).</summary>
    [Export]
    public static uint VkKeyScanW(uint ch) => VkKeyScanCore((char)ch);

    // ------------------------------------------------------------------ private helpers

    private static void SetKey(int vk, bool down)
    {
        vk &= 0xFF;
        if (down && !IsDown(vk))
        {
            PressedSinceQuery[vk] = true;
            if (vk is VK_CAPITAL or VK_NUMLOCK or VK_SCROLL)
            {
                KeyStates[vk] ^= 1;
            }
        }

        KeyStates[vk] = (byte)((KeyStates[vk] & 1) | (down ? 0x80 : 0));
    }
}
