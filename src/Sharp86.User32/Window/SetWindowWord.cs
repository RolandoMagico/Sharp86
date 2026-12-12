using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Changes a 16-bit value in the window extra bytes.</summary>
[Dll("user32.dll")]
public static class SetWindowWord
{
    public static uint Call(uint hwnd, int index, uint value)
    {
        var w = Win(hwnd);
        if (w == null || index < 0 || index + 2 > w.Extra.Length) return Fail(1413);
        uint old = BitConverter.ToUInt16(w.Extra, index);
        BitConverter.TryWriteBytes(w.Extra.AsSpan(index), (ushort)value);
        return old;
    }
}
