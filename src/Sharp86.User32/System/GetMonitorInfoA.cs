using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the size and work area of the monitor.</summary>
[Dll("user32.dll")]
public static class GetMonitorInfoA
{
    public static bool Call(uint monitor, uint info)
    {
        // MONITORINFO(EX): cbSize, rcMonitor, rcWork, dwFlags [, szDevice]
        uint size = M.Read32(info);
        G.WriteRect(info + 4, new(0, 0, 1920, 1080));
        G.WriteRect(info + 20, new(0, 0, 1920, 1040));
        M.Write32(info + 36, 1); // MONITORINFOF_PRIMARY
        if (size >= (false ? 104u : 72u)) WriteText(info + 40, @"\\.\DISPLAY1", 32, false);
        return true;
    }
}
