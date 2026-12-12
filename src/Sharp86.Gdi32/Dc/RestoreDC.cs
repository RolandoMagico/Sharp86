using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class RestoreDC
{
    public static bool Call(uint hdc, int nSavedDC)
    {
        var dc = GetDc(hdc);
        if (dc == null || dc.Saved.Count == 0) return false;
        int target = nSavedDC < 0 ? dc.Saved.Count + nSavedDC + 1 : nSavedDC;
        if (target < 1 || target > dc.Saved.Count) return false;
        while (dc.Saved.Count > target) dc.Saved.Pop();
        dc.S = dc.Saved.Pop();
        return true;
    }
}
