using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Reads or changes system-wide settings (work area, non-client metrics, …).</summary>
[Dll("user32.dll")]
public static class SystemParametersInfoA
{
    public static bool Call(uint action, uint param, uint pv, uint winIni) => SystemParametersCore(action, param, pv, false);
}
