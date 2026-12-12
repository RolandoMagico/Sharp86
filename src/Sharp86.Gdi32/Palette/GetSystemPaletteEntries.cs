using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetSystemPaletteEntries
{
    public static uint Call(uint hdc, uint start, uint count, uint pEntries) =>
        GetPaletteEntries.Call(State.Stock[DEFAULT_PALETTE], start, count, pEntries);
}
