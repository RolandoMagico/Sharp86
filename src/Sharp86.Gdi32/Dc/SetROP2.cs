using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetROP2
{
    public static int Call(uint hdc, int rop2)
    {
        var dc = GetDc(hdc);
        if (dc == null || rop2 < R2_BLACK || rop2 > R2_WHITE) return 0;
        int prev = dc.S.Rop2;
        dc.S.Rop2 = rop2;
        return prev;
    }
}
