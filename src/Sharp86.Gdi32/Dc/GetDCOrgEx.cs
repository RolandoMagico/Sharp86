using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetDCOrgEx
{
    public static bool Call(uint hdc, uint ppt)
    {
        if (GetDc(hdc) == null || ppt == 0) return false;
        WritePoint(ppt, 0, 0);
        return true;
    }
}
