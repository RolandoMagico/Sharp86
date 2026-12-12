using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreatePenIndirect
{
    public static uint Call(uint pLogPen)
    {
        if (pLogPen == 0) return 0;
        uint style = M.Read32(pLogPen);
        int width = (int)M.Read32(pLogPen + 4);
        uint color = M.Read32(pLogPen + 12);
        return CreatePen.Call((int)style, width, color);
    }
}
