using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Adds an image (only counted).</summary>
[Dll("comctl32.dll")]
public static class ImageList_Add
{
    public static int Call(uint h, uint image, uint mask) => List(h) is { } l ? l.Count++ : -1;
}
