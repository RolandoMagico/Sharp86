using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Turns a key press that matches an accelerator into WM_COMMAND (or WM_SYSCOMMAND) for the window.</summary>
[Dll("user32.dll")]
public static class TranslateAcceleratorA
{
    public static int Call(uint hwnd, uint hAccel, uint pMsg)
    {
        if (pMsg == 0 || E.Handles.Get(hAccel) is not AcceleratorTable table || Win(hwnd) is not { } w) return 0;
        var m = ReadMsg(pMsg);
        bool keyDown = m.Message is WM_KEYDOWN or WM_SYSKEYDOWN, charMsg = m.Message is WM_CHAR or WM_SYSCHAR;
        if (!keyDown && !charMsg) return 0;
        foreach (var (virt, key, cmd) in table.Entries)
        {
            bool isVirt = (virt & 0x1) != 0; // FVIRTKEY
            if (isVirt != keyDown || key != m.WParam) continue;
            if (isVirt && (((virt & 0x4) != 0) != IsDown(VK_SHIFT) || ((virt & 0x8) != 0) != IsDown(VK_CONTROL) || ((virt & 0x10) != 0) != IsDown(VK_MENU))) continue;
            Send(w, WM_COMMAND, (1u << 16) | cmd, 0, false);
            return 1;
        }
        return 0;
    }
}
