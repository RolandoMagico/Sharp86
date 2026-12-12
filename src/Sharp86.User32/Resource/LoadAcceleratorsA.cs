using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Loads an accelerator table resource.</summary>
[Dll("user32.dll")]
public static class LoadAcceleratorsA
{
    public static uint Call(uint hInstance, uint name) => LoadAcceleratorsCore(hInstance, name, false);
}
