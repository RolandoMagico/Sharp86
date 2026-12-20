using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: bitmap and image resources.</content>
public static partial class User32
{
    /// <summary>
    /// Creates a GDI bitmap from a packed DIB (BITMAPINFOHEADER + colour table + bits) in guest memory: a device-dependent
    /// bitmap, or a DIB section (LR_CREATEDIBSECTION) whose bits the program can access directly.
    /// </summary>
    public static uint BitmapFromPackedDib(uint p, bool dibSection = false)
    {
        uint hdr = M.Read32(p);
        int bits, colors;
        if (hdr == 12)
        {
            bits = M.Read16(p + 10);
            colors = bits <= 8 ? (1 << bits) * 3 : 0;
        }
        else
        {
            bits = M.Read16(p + 14);
            uint compression = M.Read32(p + 16), used = M.Read32(p + 32);
            int entries = used != 0 ? (int)used : bits <= 8 ? 1 << bits : 0;
            colors = (entries * 4) + (compression == 3 && hdr == 40 ? 12 : 0);
        }

        uint pBits = p + hdr + (uint)colors;
        return BitmapFromBits(p, pBits, dibSection);
    }

    public static uint LoadBitmapCore(uint hInst, uint name, bool wide, bool dibSection = false)
    {
        if (hInst == 0)
        {
            return Fail(ERROR_RESOURCE_NAME_NOT_FOUND); // OBM_* system bitmaps are not available
        }

        var (data, _) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_BITMAP), Res.Id(name, wide));
        return data == 0 ? Fail(ERROR_RESOURCE_NAME_NOT_FOUND) : BitmapFromPackedDib(data, dibSection);
    }

    /// <summary>Loads a .bmp file into a GDI bitmap.</summary>
    public static uint BitmapFromFile(string winPath, bool dibSection = false)
    {
        string host = E.Paths.ToHost(winPath);
        if (!File.Exists(host))
        {
            return Fail(2);
        }

        byte[] file = File.ReadAllBytes(host);
        if (file.Length < 54 || file[0] != 'B' || file[1] != 'M')
        {
            return Fail(13);
        }

        uint p = E.ProcessHeap.Alloc((uint)file.Length);
        try
        {
            M.Write(p, file.AsSpan(14));
            uint offBits = BitConverter.ToUInt32(file, 10) - 14;
            return BitmapFromBits(p, p + offBits, dibSection);
        }
        finally
        {
            E.ProcessHeap.Free(p);
        }
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Copies an image (the same handle is returned).</summary>
    [Export]
    public static uint CopyImage(uint image, uint type, int cx, int cy, uint flags) => image;

    /// <summary>Loads a bitmap resource.</summary>
    [Export]
    public static uint LoadBitmapA(uint hInstance, uint name) => LoadBitmapCore(hInstance, name, false);

    /// <summary>Loads a bitmap resource.</summary>
    [Export]
    public static uint LoadBitmapW(uint hInstance, uint name) => LoadBitmapCore(hInstance, name, true);

    /// <summary>Loads a bitmap (from resources or a .bmp file), an icon or a cursor.</summary>
    [Export]
    public static uint LoadImageA(uint hInstance, uint name, uint type, int cx, int cy, uint flags)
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
                {
                    return File.Exists(E.Paths.ToHost(ReadText(name, false)))
                        ? E.Handles.Add(new IconObject { Cursor = type == 2, Name = ReadText(name, false) })
                        : Fail(2);
                }

                return LoadIconCore(hInstance, name, false, cursor: type == 2);
            default:
                return Fail(87);
        }
    }

    /// <summary>Loads a bitmap (from resources or a .bmp file), an icon or a cursor.</summary>
    [Export]
    public static uint LoadImageW(uint hInstance, uint name, uint type, int cx, int cy, uint flags)
    {
        const uint LR_LOADFROMFILE = 0x10, LR_CREATEDIBSECTION = 0x2000;
        bool dib = (flags & LR_CREATEDIBSECTION) != 0;
        bool fromFile = (flags & LR_LOADFROMFILE) != 0;
        switch (type)
        {
            case 0: // IMAGE_BITMAP
                return fromFile ? BitmapFromFile(ReadText(name, true), dib) : LoadBitmapCore(hInstance, name, true, dib);
            case 1 or 2: // IMAGE_ICON, IMAGE_CURSOR
                if (fromFile)
                {
                    return File.Exists(E.Paths.ToHost(ReadText(name, true)))
                        ? E.Handles.Add(new IconObject { Cursor = type == 2, Name = ReadText(name, true) })
                        : Fail(2);
                }

                return LoadIconCore(hInstance, name, true, cursor: type == 2);
            default:
                return Fail(87);
        }
    }

    // ------------------------------------------------------------------ private helpers

    private static uint BitmapFromBits(uint pbmi, uint pBits, bool dibSection)
    {
        uint compression = M.Read32(pbmi) >= 40 ? M.Read32(pbmi + 16) : 0;
        if (dibSection && compression is 0 or 3)
        {
            // BI_RGB, BI_BITFIELDS (RLE bitmaps become device-dependent bitmaps)
            uint ppv = E.ProcessHeap.Alloc(4, true);
            try
            {
                uint h = Gdi32.CreateDIBSection(0, pbmi, Gdi32.DIB_RGB_COLORS, ppv, 0, 0);
                if (h == 0)
                {
                    return 0;
                }

                bool core = M.Read32(pbmi) == 12;
                int width = core ? M.Read16(pbmi + 4) : (int)M.Read32(pbmi + 4);
                int height = Math.Abs(core ? (short)M.Read16(pbmi + 6) : (int)M.Read32(pbmi + 8));
                int bpp = core ? M.Read16(pbmi + 10) : M.Read16(pbmi + 14);
                int stride = (((width * bpp) + 31) / 32) * 4;
                M.Write(M.Read32(ppv), M.ReadBytes(pBits, stride * height));
                return h;
            }
            finally
            {
                E.ProcessHeap.Free(ppv);
            }
        }

        return Gdi32.CreateDIBitmap(Gdi32.ScreenDcHandle, pbmi, Gdi32.CBM_INIT, pBits, pbmi, Gdi32.DIB_RGB_COLORS);
    }
}
