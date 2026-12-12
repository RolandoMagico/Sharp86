using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ResetDCA
{
    public static uint Call(uint hdc, uint pDevMode) => GetDc(hdc) != null ? hdc : 0;
}
