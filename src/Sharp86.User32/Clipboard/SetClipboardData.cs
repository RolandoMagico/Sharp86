using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Puts data (a global memory handle) on the clipboard.</summary>
[Dll("user32.dll")]
public static class SetClipboardData
{
    public static uint Call(uint format, uint data)
    {
        Clipboard[format] = data;
        return data;
    }
}
