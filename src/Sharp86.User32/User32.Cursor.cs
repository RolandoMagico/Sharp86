using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: cursors and icons.</content>
public static partial class User32
{
    private static readonly Dictionary<(bool, uint), uint> StockIcons = new();

    /// <summary>LoadIcon/LoadCursor: predefined IDI_*/IDC_* (hInst 0) or a group resource of the module.</summary>
    public static uint LoadIconCore(uint hInst, uint name, bool wide, bool cursor)
    {
        if (hInst == 0 && (name >> 16) == 0)
        {
            if (!StockIcons.TryGetValue((cursor, name), out uint h) || E.Handles.Get(h) is not IconObject)
            {
                StockIcons[(cursor, name)] = h = E.Handles.Add(new IconObject { Cursor = cursor, Name = "#" + name });
            }

            return h;
        }

        var id = Res.Id(name, wide);
        ushort type = cursor ? PeResources.RT_GROUP_CURSOR : PeResources.RT_GROUP_ICON;
        if (Res.Find(hInst, ResId.FromId(type), id) == 0)
        {
            return Fail(ERROR_RESOURCE_NAME_NOT_FOUND);
        }

        return E.Handles.Add(new IconObject { Cursor = cursor, Name = id.ToString() });
    }

    /// <summary>
    /// Reads the icon Windows Explorer shows for the EXE: its first icon group, and from it the largest image with the
    /// most colors. Images in PNG format are skipped (a program with one also has smaller bitmaps).
    /// </summary>
    /// <returns>The pixels (0xAARRGGBB, from the top) and the size, or null if the EXE has no usable icon.</returns>
    public static (uint[] Pixels, int Width, int Height)? ProgramIcon()
    {
        var group = ResId.FromId(PeResources.RT_GROUP_ICON);
        var names = PeResources.Names(M, E.MainModule.Base, group);
        if (names.Count == 0)
        {
            return null;
        }

        // GRPICONDIR: reserved, type, count; entries of 14 bytes with the ID of the RT_ICON resource at the end
        uint dir = Res.Load(0, group, names[0]).Data;
        var best = Enumerable.Range(0, M.Read16(dir + 4))
            .Select(i => DecodeIcon(M.Read16(dir + 6 + ((uint)i * 14) + 12)))
            .Where(icon => icon != null)
            .MaxBy(icon => (icon!.Value.Width, icon.Value.BitCount));
        return best is var (pixels, width, height, _) ? (pixels, width, height) : null;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Confines the cursor to a rectangle.</summary>
    [Export]
    public static bool ClipCursor(uint rect) => true;

    /// <summary>Copies an icon.</summary>
    [Export]
    public static uint CopyIcon(uint icon) => icon;

    /// <summary>Creates an icon or cursor from resource data.</summary>
    [Export]
    public static uint CreateIconFromResourceEx(uint bits, uint size, bool icon, uint version, int cx, int cy, uint flags) => E.Handles.Add(new IconObject { Cursor = !icon });

    /// <summary>Creates an icon or cursor from bitmaps.</summary>
    [Export]
    public static uint CreateIconIndirect(uint info) => E.Handles.Add(new IconObject { Cursor = M.Read32(info) == 0 });

    /// <summary>Destroys a cursor.</summary>
    [Export]
    public static bool DestroyCursor(uint cursor) => true;

    /// <summary>Destroys an icon.</summary>
    [Export]
    public static bool DestroyIcon(uint icon) => true;

    /// <summary>Draws an icon (icons have no image headless).</summary>
    [Export]
    public static bool DrawIcon(uint hdc, int x, int y, uint icon) => true;

    /// <summary>Draws an icon (icons have no image headless).</summary>
    [Export]
    public static bool DrawIconEx(uint hdc, int x, int y, uint icon, int cx, int cy, uint step, uint brush, uint flags) => true;

    /// <summary>Returns the rectangle the cursor is confined to (the whole screen).</summary>
    [Export]
    public static bool GetClipCursor(uint rect)
    {
        Gdi32.WriteRect(rect, new(0, 0, 1920, 1080));
        return true;
    }

    /// <summary>Returns the current mouse cursor.</summary>
    [Export]
    public static uint GetCursor() => Ui.Cursor;

    /// <summary>Returns the cursor state, shape and position.</summary>
    [Export]
    public static bool GetCursorInfo(uint info)
    {
        // CURSORINFO: cbSize, flags, hCursor, ptScreenPos
        M.Write32(info + 4, Ui.CursorShow >= 0 ? 1u : 0u);
        M.Write32(info + 8, Ui.Cursor);
        M.Write32(info + 12, (uint)Ui.CursorX);
        M.Write32(info + 16, (uint)Ui.CursorY);
        return true;
    }

    /// <summary>Returns the mouse position (host mouse input is processed first).</summary>
    [Export]
    public static bool GetCursorPos(uint pt)
    {
        if (pt == 0)
        {
            return false;
        }

        PumpInput();
        M.Write32(pt, (uint)Ui.CursorX);
        M.Write32(pt + 4, (uint)Ui.CursorY);
        return true;
    }

    /// <summary>Returns information about an icon (it has no bitmaps headless).</summary>
    [Export]
    public static bool GetIconInfo(uint icon, uint info)
    {
        // ICONINFO: fIcon, xHotspot, yHotspot, hbmMask, hbmColor
        M.Fill(info, 0, 20);
        M.Write32(info, E.Handles.Get(icon) is IconObject { Cursor: true } ? 0u : 1u);
        return true;
    }

    /// <summary>Returns the mouse position in physical coordinates.</summary>
    [Export]
    public static bool GetPhysicalCursorPos(uint pt) => GetCursorPos(pt);

    /// <summary>LoadCursorA, LoadCursorW: loads a cursor (IDC_* or a resource).</summary>
    [ExportAnsiAndWide]
    public static uint LoadCursor(uint hInstance, uint name, bool wide) => LoadIconCore(hInstance, name, wide, cursor: true);

    /// <summary>LoadCursorFromFileA, LoadCursorFromFileW: loads a cursor from a .cur/.ani file.</summary>
    [ExportAnsiAndWide]
    public static uint LoadCursorFromFile(uint fileName, bool wide) => E.Handles.Add(new IconObject { Cursor = true, Name = ReadText(fileName, wide) });

    /// <summary>LoadIconA, LoadIconW: loads an icon (IDI_* or a resource). Icons are handles without an image headless.</summary>
    [ExportAnsiAndWide]
    public static uint LoadIcon(uint hInstance, uint name, bool wide) => LoadIconCore(hInstance, name, wide, cursor: false);

    /// <summary>Picks the best icon from an icon directory (the first entry).</summary>
    [Export]
    public static int LookupIconIdFromDirectoryEx(uint dir, bool icon, int cx, int cy, uint flags) => M.Read16(dir + 4) > 0 ? M.Read16(dir + 6 + 12) : 0;

    /// <summary>Restores a minimized window.</summary>
    [Export]
    public static bool OpenIcon(uint hwnd) => Win(hwnd) is { } w && !ShowWindowCore(w, SW_RESTORE) | true;

    /// <summary>Sets the mouse cursor shape.</summary>
    [Export]
    public static uint SetCursor(uint cursor)
    {
        uint old = Ui.Cursor;
        Ui.Cursor = cursor;
        return old;
    }

    /// <summary>Moves the mouse cursor.</summary>
    [Export]
    public static bool SetCursorPos(int x, int y)
    {
        PumpInput(); // movements that happened before belong to the old position
        Ui.CursorX = Math.Clamp(x, 0, ScreenWidth - 1);
        Ui.CursorY = Math.Clamp(y, 0, ScreenHeight - 1);
        if (Ui.CursorShow < 0 && !Ui.CursorWarped)
        {
            Ui.CursorWarped = true;
            UpdateMouseMode();
        }

        return true;
    }

    /// <summary>Increments or decrements the cursor display counter.</summary>
    [Export]
    public static int ShowCursor(bool show)
    {
        int n = Ui.CursorShow += show ? 1 : -1;
        UpdateMouseMode();
        return n;
    }

    /// <summary>Decodes an RT_ICON resource: a DIB of double height, the colors followed by the transparency mask (1 = transparent).</summary>
    private static (uint[] Pixels, int Width, int Height, int BitCount)? DecodeIcon(ushort id)
    {
        var (dib, size) = Res.Load(0, ResId.FromId(PeResources.RT_ICON), ResId.FromId(id));
        if (size < 40 || M.Read32(dib) != 40 || !Gdi32.ReadDibHeader(dib, out var info) || info.Width > 256 || info.Height > 512)
        {
            return null;
        }

        info.Height /= 2;
        var palette = Gdi32.ReadDibPalette(null, dib, info, Gdi32.DIB_RGB_COLORS);
        int stride = Gdi32.DibStrideBytes(info.Width, info.BitCount), maskStride = Gdi32.DibStrideBytes(info.Width, 1);
        uint colors = (uint)(info.HeaderSize + ((palette?.Length ?? 0) * 4)), mask = colors + (uint)(stride * info.Height);
        if (mask + (maskStride * info.Height) > size)
        {
            return null;
        }

        var pixels = Gdi32.DecodeDibBits(info, palette, dib + colors);
        for (int i = 0; i < pixels.Length; i++)
        {
            int x = i % info.Width, row = info.Height - 1 - (i / info.Width);
            uint alpha = info.BitCount == 32
                ? M.Read8(dib + colors + (uint)((row * stride) + (x * 4) + 3))
                : ((M.Read8(dib + mask + (uint)((row * maskStride) + (x / 8))) << (x % 8)) & 0x80) != 0 ? 0u : 255u;
            pixels[i] = (pixels[i] & 0xFFFFFF) | (alpha << 24);
        }

        return (pixels, info.Width, info.Height, info.BitCount);
    }

    /// <summary>An icon or cursor handle (the image itself is not needed headless).</summary>
    public sealed class IconObject
    {
        public bool Cursor;
        public string Name = string.Empty;
    }
}
