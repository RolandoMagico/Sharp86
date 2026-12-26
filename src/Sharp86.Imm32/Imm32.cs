using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <summary>imm32.dll (input methods for Asian languages): there are none, so no window has an input context.</summary>
[Dll("imm32.dll")]
public static class Imm32
{
    /// <summary>Assigns an input context to a window; returns the previous one.</summary>
    [Export]
    public static uint ImmAssociateContext(uint hwnd, uint context) => 0;

    [Export]
    public static uint ImmGetContext(uint hwnd) => 0;

    [Export]
    public static bool ImmNotifyIME(uint context, uint action, uint index, uint value) => false;

    [Export]
    public static bool ImmReleaseContext(uint hwnd, uint context) => true;

    [Export]
    public static bool ImmSetOpenStatus(uint context, bool open) => false;
}
