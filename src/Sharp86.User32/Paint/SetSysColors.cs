using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Changes system colours (for this process).</summary>
[Dll("user32.dll")]
public static class SetSysColors
{
    public static bool Call(int count, uint indexes, uint colors)
    {
        for (int i = 0; i < count; i++)
        {
            int idx = (int)M.Read32(indexes + (uint)i * 4);
            if ((uint)idx < (uint)SysColors.Length) SysColors[idx] = M.Read32(colors + (uint)i * 4);
        }
        return true;
    }
}
