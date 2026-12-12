using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class EqualRgn
{
    public static bool Call(uint h1, uint h2)
    {
        var r1 = E.Handles.Get<GdiRegion>(h1);
        var r2 = E.Handles.Get<GdiRegion>(h2);
        if (r1 == null || r2 == null) return false;
        return CombineRegions(r1, r2, RGN_XOR).Rects.Count == 0;
    }
}
