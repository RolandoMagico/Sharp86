using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Loads a cursor from a .cur/.ani file.</summary>
[Dll("user32.dll")]
public static class LoadCursorFromFileA
{
    public static uint Call(uint fileName) => E.Handles.Add(new IconObject { Cursor = true, Name = ReadText(fileName, false) });
}
