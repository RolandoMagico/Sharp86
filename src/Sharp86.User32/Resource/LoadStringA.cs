using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Loads a string resource (ANSI).</summary>
[Dll("user32.dll")]
public static class LoadStringA
{
    public static int Call(uint hInstance, uint id, uint buf, int max)
    {
        string? s = LoadStringCore(hInstance, id);
        if (buf == 0 || max <= 0) return 0;
        if (s == null) { M.Write8(buf, 0); return 0; }
        return WriteText(buf, s, (uint)max, false);
    }
}
