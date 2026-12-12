using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Creates an icon or cursor from resource data.</summary>
[Dll("user32.dll")]
public static class CreateIconFromResourceEx
{
    public static uint Call(uint bits, uint size, bool icon, uint version, int cx, int cy, uint flags) => E.Handles.Add(new IconObject { Cursor = !icon });
}
