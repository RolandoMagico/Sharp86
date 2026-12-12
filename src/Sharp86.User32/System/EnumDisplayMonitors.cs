using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Calls a callback for every monitor (one).</summary>
[Dll("user32.dll")]
public static class EnumDisplayMonitors
{
    public static bool Call(uint hdc, uint clip, uint proc, uint lParam)
    {
        uint rect = E.ProcessHeap.Alloc(16);
        G.WriteRect(rect, new(0, 0, 1920, 1080));
        E.CallGuest(proc, MonitorHandle, hdc, rect, lParam);
        E.ProcessHeap.Free(rect);
        return true;
    }
}
