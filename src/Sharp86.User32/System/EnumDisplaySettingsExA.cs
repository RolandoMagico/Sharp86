using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the display mode (1920x1080, 32 bit, 60 Hz).</summary>
[Dll("user32.dll")]
public static class EnumDisplaySettingsExA
{
    public static bool Call(uint device, uint mode, uint devMode, uint flags) => EnumDisplaySettingsA.Call(device, mode, devMode);
}
