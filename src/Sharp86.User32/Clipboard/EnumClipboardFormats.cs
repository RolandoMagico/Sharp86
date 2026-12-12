using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Enumerates the formats on the clipboard.</summary>
[Dll("user32.dll")]
public static class EnumClipboardFormats
{
    public static uint Call(uint format) => Clipboard.Keys.Order().FirstOrDefault(k => k > format);
}
