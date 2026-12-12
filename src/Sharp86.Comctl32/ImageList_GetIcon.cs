using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Creates an icon from an image (not available headless).</summary>
[Dll("comctl32.dll")]
public static class ImageList_GetIcon
{
    public static uint Call(uint h, int index, uint flags) => 0;
}
