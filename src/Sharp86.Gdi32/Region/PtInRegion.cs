using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PtInRegion
{
    public static bool Call(uint hrgn, int x, int y) => E.Handles.Get<GdiRegion>(hrgn)?.ContainsPoint(x, y) ?? false;
}
