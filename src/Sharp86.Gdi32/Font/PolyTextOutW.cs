using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PolyTextOutW
{
    public static bool Call(uint hdc, uint ppt, int nstrings) => PolyTextOutA.PolyTextOutImpl(hdc, ppt, nstrings, wide: true);
}
