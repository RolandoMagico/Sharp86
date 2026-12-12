using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetAspectRatioFilterEx
{
    public static bool Call(uint hdc, uint psz)
    {
        if (GetDc(hdc) == null || psz == 0) return false;
        WriteSize(psz, 1, 1);
        return true;
    }
}
