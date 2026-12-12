using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class WidenPath
{
    public static bool Call(uint hdc)
    {
        var dc = GetDc(hdc);
        return dc != null && dc.PathReady && FlattenPath.Call(hdc);
    }
}
