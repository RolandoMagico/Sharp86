using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SaveDC
{
    public static int Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null) return 0;
        dc.Saved.Push(dc.S.Clone());
        return dc.Saved.Count;
    }
}
