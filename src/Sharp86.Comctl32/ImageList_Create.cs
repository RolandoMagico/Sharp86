using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Creates an image list.</summary>
[Dll("comctl32.dll")]
public static class ImageList_Create
{
    public static uint Call(int cx, int cy, uint flags, int initial, int grow) => E.Handles.Add(new ImageList { Cx = cx, Cy = cy, Flags = flags, Max = initial });
}
