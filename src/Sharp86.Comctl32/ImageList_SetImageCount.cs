using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Sets the number of images.</summary>
[Dll("comctl32.dll")]
public static class ImageList_SetImageCount
{
    public static bool Call(uint h, uint count) => List(h) is { } l && (l.Count = (int)count) >= 0;
}
