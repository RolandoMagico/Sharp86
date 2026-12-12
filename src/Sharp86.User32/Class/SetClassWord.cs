using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Changes a 16-bit value in the class extra bytes.</summary>
[Dll("user32.dll")]
public static class SetClassWord
{
    public static uint Call(uint hwnd, int index, uint value)
    {
        var w = Win(hwnd);
        if (w == null) return Fail(ERROR_INVALID_WINDOW_HANDLE);
        if (index < 0 || index + 2 > w.Class.Extra.Length) return Fail(1413);
        uint old = BitConverter.ToUInt16(w.Class.Extra, index);
        BitConverter.TryWriteBytes(w.Class.Extra.AsSpan(index), (ushort)value);
        return old;
    }
}
