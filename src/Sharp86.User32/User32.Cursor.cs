using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: cursors and icons.</content>
public static partial class User32
{
    /// <summary>An icon or cursor handle (the image itself is not needed headless).</summary>
    public sealed class IconObject
    {
        public bool Cursor;
        public string Name = string.Empty;
    }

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

    /// <summary>Loads a cursor (IDC_* or a resource).</summary>
    [Export]
    public static uint LoadCursorA(uint hInstance, uint name) => LoadIconCore(hInstance, name, false, cursor: true);

    /// <summary>Loads a cursor from a .cur/.ani file.</summary>
    [Export]
    public static uint LoadCursorFromFileA(uint fileName) => E.Handles.Add(new IconObject { Cursor = true, Name = ReadText(fileName, false) });

    /// <summary>Loads a cursor from a .cur/.ani file.</summary>
    [Export]
    public static uint LoadCursorFromFileW(uint fileName) => E.Handles.Add(new IconObject { Cursor = true, Name = ReadText(fileName, true) });

    /// <summary>Loads a cursor (IDC_* or a resource).</summary>
    [Export]
    public static uint LoadCursorW(uint hInstance, uint name) => LoadIconCore(hInstance, name, true, cursor: true);

    /// <summary>Loads an icon (IDI_* or a resource). Icons are handles without an image headless.</summary>
    [Export]
    public static uint LoadIconA(uint hInstance, uint name) => LoadIconCore(hInstance, name, false, cursor: false);

    /// <summary>Loads an icon (IDI_* or a resource). Icons are handles without an image headless.</summary>
    [Export]
    public static uint LoadIconW(uint hInstance, uint name) => LoadIconCore(hInstance, name, true, cursor: false);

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
}
