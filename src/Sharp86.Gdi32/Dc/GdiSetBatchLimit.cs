using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GdiSetBatchLimit
{
    public static uint Call(uint limit)
    {
        uint old = State.BatchLimit;
        State.BatchLimit = limit == 0 ? 20u : limit;
        return old;
    }
}
