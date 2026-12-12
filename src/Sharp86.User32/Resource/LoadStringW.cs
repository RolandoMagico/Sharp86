using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Loads a string resource (UTF-16; with cchBufferMax 0 it returns a pointer into the resource).</summary>
[Dll("user32.dll")]
public static class LoadStringW
{
    public static int Call(uint hInstance, uint id, uint buf, int max)
    {
        if (max == 0)
        {
            // returns a read-only pointer to the string inside the resource
            var (p, len) = LoadStringPointer(hInstance, id);
            if (buf != 0) M.Write32(buf, p);
            return len;
        }
        string? s = LoadStringCore(hInstance, id);
        if (buf == 0 || max < 0) return 0;
        if (s == null) { M.Write16(buf, 0); return 0; }
        return WriteText(buf, s, (uint)max, true);
    }
}
