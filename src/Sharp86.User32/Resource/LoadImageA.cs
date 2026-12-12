using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Loads a bitmap (from resources or a .bmp file), an icon or a cursor.</summary>
[Dll("user32.dll")]
public static class LoadImageA
{
    public static uint Call(uint hInstance, uint name, uint type, int cx, int cy, uint flags)
    {
        const uint LR_LOADFROMFILE = 0x10, LR_CREATEDIBSECTION = 0x2000;
        bool dib = (flags & LR_CREATEDIBSECTION) != 0;
        bool fromFile = (flags & LR_LOADFROMFILE) != 0;
        switch (type)
        {
            case 0: // IMAGE_BITMAP
                return fromFile ? BitmapFromFile(ReadText(name, false), dib) : LoadBitmapCore(hInstance, name, false, dib);
            case 1 or 2: // IMAGE_ICON, IMAGE_CURSOR
                if (fromFile)
                    return File.Exists(E.Paths.ToHost(ReadText(name, false)))
                        ? E.Handles.Add(new IconObject { Cursor = type == 2, Name = ReadText(name, false) }) : Fail(2);
                return LoadIconCore(hInstance, name, false, cursor: type == 2);
            default:
                return Fail(87);
        }
    }
}
