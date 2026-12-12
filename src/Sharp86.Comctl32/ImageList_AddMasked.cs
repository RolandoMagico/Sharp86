using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Adds an image with a mask colour (only counted).</summary>
[Dll("comctl32.dll")]
public static class ImageList_AddMasked
{
    public static int Call(uint h, uint image, uint maskColor) => List(h) is { } l ? l.Count++ : -1;
}
