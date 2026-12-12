using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Creates an image list from a bitmap resource.</summary>
[Dll("comctl32.dll")]
public static class ImageList_LoadImageA
{
    public static uint Call(uint hInst, uint name, int cx, int grow, uint mask, uint type, uint flags)
    {
        uint bmp = Sharp86.User32.User32Shared.LoadBitmapCore(hInst, name, false);
        return E.Handles.Add(new ImageList { Cx = cx, Cy = cx, Count = bmp != 0 ? 1 : 0 });
    }
}
