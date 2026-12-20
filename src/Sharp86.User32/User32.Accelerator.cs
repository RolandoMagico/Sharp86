using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: keyboard accelerators.</content>
public static partial class User32
{
    public static uint LoadAcceleratorsCore(uint hInst, uint name, bool wide)
    {
        var (data, size) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_ACCELERATOR), Res.Id(name, wide));
        if (data == 0)
        {
            return Fail(ERROR_RESOURCE_NAME_NOT_FOUND);
        }

        var t = new AcceleratorTable();
        for (uint p = data; p + 8 <= data + size; p += 8)
        {
            ushort flags = M.Read16(p);
            t.Entries.Add(((byte)flags, M.Read16(p + 2), M.Read16(p + 4)));
            if ((flags & 0x80) != 0)
            {
                break;
            }
        }

        return E.Handles.Add(t);
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>CreateAcceleratorTableA, CreateAcceleratorTableW: creates an accelerator table.</summary>
    [ExportAnsiAndWide]
    public static uint CreateAcceleratorTable(uint entries, int count)
    {
        var t = new AcceleratorTable();
        for (int i = 0; i < count; i++)
        {
            uint p = entries + ((uint)i * 6); // ACCEL: fVirt (BYTE), key (WORD), cmd (WORD)
            t.Entries.Add((M.Read8(p), M.Read16(p + 2), M.Read16(p + 4)));
        }

        return E.Handles.Add(t);
    }

    /// <summary>Destroys an accelerator table.</summary>
    [Export]
    public static bool DestroyAcceleratorTable(uint table) => E.Handles.Get(table) is AcceleratorTable && E.Handles.Close(table);

    /// <summary>LoadAcceleratorsA, LoadAcceleratorsW: loads an accelerator table resource.</summary>
    [ExportAnsiAndWide]
    public static uint LoadAccelerators(uint hInstance, uint name, bool wide) => LoadAcceleratorsCore(hInstance, name, wide);

    /// <summary>TranslateAcceleratorA, TranslateAcceleratorW: turns a key press that matches an accelerator into WM_COMMAND (or WM_SYSCOMMAND) for the window.</summary>
    [ExportAnsiAndWide]
    public static int TranslateAccelerator(uint hwnd, uint hAccel, uint pMsg, bool wide)
    {
        if (pMsg == 0 || E.Handles.Get(hAccel) is not AcceleratorTable table || Win(hwnd) is not { } w)
        {
            return 0;
        }

        var m = ReadMsg(pMsg);
        bool keyDown = m.Message is WM_KEYDOWN or WM_SYSKEYDOWN, charMsg = m.Message is WM_CHAR or WM_SYSCHAR;
        if (!keyDown && !charMsg)
        {
            return 0;
        }

        foreach (var (virt, key, cmd) in table.Entries)
        {
            bool isVirt = (virt & 0x1) != 0; // FVIRTKEY
            if (isVirt != keyDown || key != m.WParam)
            {
                continue;
            }

            if (isVirt && (((virt & 0x4) != 0) != IsDown(VK_SHIFT) || ((virt & 0x8) != 0) != IsDown(VK_CONTROL) || ((virt & 0x10) != 0) != IsDown(VK_MENU)))
            {
                continue;
            }

            Send(w, WM_COMMAND, (1u << 16) | cmd, 0, wide);
            return 1;
        }

        return 0;
    }

    /// <summary>Translates MDI accelerator keys (no keyboard input headless).</summary>
    [Export]
    public static bool TranslateMDISysAccel(uint hwnd, uint pMsg) => false;

    public sealed class AcceleratorTable
    {
        public readonly List<(byte Virt, ushort Key, ushort Cmd)> Entries = [];
    }
}
