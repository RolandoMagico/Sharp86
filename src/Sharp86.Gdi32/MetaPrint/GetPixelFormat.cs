using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetPixelFormat
{
    public static int Call(uint hdc) => GetDc(hdc)?.PixelFormat ?? 0;
}
