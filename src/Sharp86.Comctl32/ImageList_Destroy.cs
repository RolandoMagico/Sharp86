using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Destroys an image list.</summary>
[Dll("comctl32.dll")]
public static class ImageList_Destroy
{
    public static bool Call(uint h) => List(h) != null && E.Handles.Close(h);
}
