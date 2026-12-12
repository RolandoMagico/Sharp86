using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Destroys an accelerator table.</summary>
[Dll("user32.dll")]
public static class DestroyAcceleratorTable
{
    public static bool Call(uint table) => E.Handles.Get(table) is AcceleratorTable && E.Handles.Close(table);
}
