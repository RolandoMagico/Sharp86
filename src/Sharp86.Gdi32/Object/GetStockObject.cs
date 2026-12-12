using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetStockObject
{
    public static uint Call(int i) => (uint)i < (uint)State.Stock.Length ? State.Stock[i] : 0;
}
