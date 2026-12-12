using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Returns the number of images.</summary>
[Dll("comctl32.dll")]
public static class ImageList_GetImageCount
{
    public static int Call(uint h) => List(h)?.Count ?? 0;
}
