using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetBkMode
{
    public static int Call(uint hdc) => GetDc(hdc)?.S.BkMode ?? 0;
}
