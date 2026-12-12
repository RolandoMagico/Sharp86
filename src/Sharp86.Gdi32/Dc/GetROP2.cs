using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetROP2
{
    public static int Call(uint hdc) => GetDc(hdc)?.S.Rop2 ?? 0;
}
