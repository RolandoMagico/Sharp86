using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SelectClipRgn
{
    public static int Call(uint hdc, uint hrgn) => ExtSelectClipRgn.Call(hdc, hrgn, RGN_COPY);
}
