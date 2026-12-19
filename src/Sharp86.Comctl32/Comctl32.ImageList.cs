using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>comctl32.dll: image lists.</content>
public static partial class Comctl32
{
    /// <summary>An image list: image size and count (images are not drawn headless).</summary>
    public sealed class ImageList
    {
        public int Cx;
        public int Cy;
        public int Count;
        public int Max;
        public uint Flags;
        public uint BkColor = 0xFFFFFFFF;
    }

    public static ImageList? List(uint h) => E.Handles.Get(h) as ImageList;

    // ------------------------------------------------------------------ exported functions

    /// <summary>Adds an image (only counted).</summary>
    [Export]
    public static int ImageList_Add(uint h, uint image, uint mask) => List(h) is { } l ? l.Count++ : -1;

    /// <summary>Adds an image with a mask colour (only counted).</summary>
    [Export]
    public static int ImageList_AddMasked(uint h, uint image, uint maskColor) => List(h) is { } l ? l.Count++ : -1;

    /// <summary>Creates an image list.</summary>
    [Export]
    public static uint ImageList_Create(int cx, int cy, uint flags, int initial, int grow) => E.Handles.Add(new ImageList { Cx = cx, Cy = cy, Flags = flags, Max = initial });

    /// <summary>Destroys an image list.</summary>
    [Export]
    public static bool ImageList_Destroy(uint h) => List(h) != null && E.Handles.Close(h);

    /// <summary>Draws an image (images have no pixels headless).</summary>
    [Export]
    public static bool ImageList_Draw(uint h, int index, uint hdc, int x, int y, uint style) => List(h) != null;

    /// <summary>Draws an image (images have no pixels headless).</summary>
    [Export]
    public static bool ImageList_DrawEx(uint h, int index, uint hdc, int x, int y, int dx, int dy, uint bk, uint fg, uint style) => List(h) != null;

    /// <summary>Returns the background colour.</summary>
    [Export]
    public static uint ImageList_GetBkColor(uint h) => List(h)?.BkColor ?? 0xFFFFFFFF;

    /// <summary>Creates an icon from an image (not available headless).</summary>
    [Export]
    public static uint ImageList_GetIcon(uint h, int index, uint flags) => 0;

    /// <summary>Returns the image size.</summary>
    [Export]
    public static bool ImageList_GetIconSize(uint h, uint pcx, uint pcy)
    {
        var l = List(h);
        if (l == null)
        {
            return false;
        }

        if (pcx != 0)
        {
            M.Write32(pcx, (uint)l.Cx);
        }

        if (pcy != 0)
        {
            M.Write32(pcy, (uint)l.Cy);
        }

        return true;
    }

    /// <summary>Returns the number of images.</summary>
    [Export]
    public static int ImageList_GetImageCount(uint h) => List(h)?.Count ?? 0;

    /// <summary>Creates an image list from a bitmap resource.</summary>
    [Export]
    public static uint ImageList_LoadImageA(uint hInst, uint name, int cx, int grow, uint mask, uint type, uint flags)
    {
        uint bmp = User32.LoadBitmapCore(hInst, name, false);
        return E.Handles.Add(new ImageList { Cx = cx, Cy = cx, Count = bmp != 0 ? 1 : 0 });
    }

    /// <summary>Creates an image list from a bitmap resource.</summary>
    [Export]
    public static uint ImageList_LoadImageW(uint hInst, uint name, int cx, int grow, uint mask, uint type, uint flags)
    {
        uint bmp = User32.LoadBitmapCore(hInst, name, true);
        return E.Handles.Add(new ImageList { Cx = cx, Cy = cx, Count = bmp != 0 ? 1 : 0 });
    }

    /// <summary>Removes an image (or all with -1).</summary>
    [Export]
    public static bool ImageList_Remove(uint h, int index)
    {
        var l = List(h);
        if (l == null)
        {
            return false;
        }

        if (index < 0)
        {
            l.Count = 0;
        }
        else if (index < l.Count)
        {
            l.Count--;
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>Adds or replaces an icon (only counted).</summary>
    [Export]
    public static int ImageList_ReplaceIcon(uint h, int index, uint icon)
    {
        var l = List(h);
        if (l == null)
        {
            return -1;
        }

        if (index < 0)
        {
            return l.Count++;
        }

        return index < l.Count ? index : -1;
    }

    /// <summary>Sets the background colour.</summary>
    [Export]
    public static uint ImageList_SetBkColor(uint h, uint color)
    {
        var l = List(h);
        if (l == null)
        {
            return 0xFFFFFFFF;
        }

        uint old = l.BkColor;
        l.BkColor = color;
        return old;
    }

    /// <summary>Sets the image size (removes all images).</summary>
    [Export]
    public static bool ImageList_SetIconSize(uint h, int cx, int cy)
    {
        var l = List(h);
        if (l == null)
        {
            return false;
        }

        l.Cx = cx;
        l.Cy = cy;
        l.Count = 0;
        return true;
    }

    /// <summary>Sets the number of images.</summary>
    [Export]
    public static bool ImageList_SetImageCount(uint h, uint count) => List(h) is { } l && (l.Count = (int)count) >= 0;
}
