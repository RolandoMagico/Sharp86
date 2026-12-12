using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Draws an image (images have no pixels headless).</summary>
[Dll("comctl32.dll")]
public static class ImageList_DrawEx
{
    public static bool Call(uint h, int index, uint hdc, int x, int y, int dx, int dy, uint bk, uint fg, uint style) => List(h) != null;
}
