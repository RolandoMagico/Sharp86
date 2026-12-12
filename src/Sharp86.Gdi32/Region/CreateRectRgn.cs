using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateRectRgn
{
    public static uint Call(int x1, int y1, int x2, int y2)
    {
        var r = new GdiRect(x1, y1, x2, y2).Normalized();
        var rgn = r.IsEmpty ? new GdiRegion() : new GdiRegion([r]);
        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }
}
