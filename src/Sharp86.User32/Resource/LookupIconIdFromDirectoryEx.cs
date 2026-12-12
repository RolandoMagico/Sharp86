using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Picks the best icon from an icon directory (the first entry).</summary>
[Dll("user32.dll")]
public static class LookupIconIdFromDirectoryEx
{
    public static int Call(uint dir, bool icon, int cx, int cy, uint flags) => M.Read16(dir + 4) > 0 ? M.Read16(dir + 6 + 12) : 0;
}
