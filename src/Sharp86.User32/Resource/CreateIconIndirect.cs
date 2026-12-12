using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Creates an icon or cursor from bitmaps.</summary>
[Dll("user32.dll")]
public static class CreateIconIndirect
{
    public static uint Call(uint info) => E.Handles.Add(new IconObject { Cursor = M.Read32(info) == 0 });
}
