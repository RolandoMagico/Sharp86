using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Menus, icons, cursors, accelerators, strings and bitmaps from resources.</summary>
public static partial class User32Shared
{
    // ------------------------------------------------------------------ menus

    public const uint MF_BYCOMMAND = 0, MF_BYPOSITION = 0x400, MF_SEPARATOR = 0x800, MF_GRAYED = 0x1, MF_DISABLED = 0x2,
        MF_CHECKED = 0x8, MF_POPUP = 0x10, MF_STRING = 0, MF_END = 0x80, MF_OWNERDRAW = 0x100, MF_BITMAP = 0x4;

    public sealed class MenuItem
    {
        public uint Flags, Id;
        public string Text = "";
        public MenuObject? Sub;
        public bool Separator => (Flags & MF_SEPARATOR) != 0;
    }

    public sealed class MenuObject
    {
        public uint Handle;
        public readonly List<MenuItem> Items = [];
        public bool Popup;
    }

    public static MenuObject? Menu(uint h) => E.Handles.Get(h) as MenuObject;

    public static MenuObject NewMenu(bool popup)
    {
        var m = new MenuObject { Popup = popup };
        m.Handle = E.Handles.Add(m);
        return m;
    }

    /// <summary>Finds an item by command ID (searching submenus) or by position.</summary>
    public static (MenuObject menu, int index)? FindItem(MenuObject m, uint item, uint flags)
    {
        if ((flags & MF_BYPOSITION) != 0) return item < m.Items.Count ? (m, (int)item) : null;
        for (int i = 0; i < m.Items.Count; i++)
        {
            var it = m.Items[i];
            if (it.Sub == null && it.Id == item) return (m, i);
            if (it.Sub != null)
            {
                if (it.Id == item) return (m, i);
                var r = FindItem(it.Sub, item, flags);
                if (r != null) return r;
            }
        }
        return null;
    }

    /// <summary>Builds a menu item from AppendMenu/InsertMenu/ModifyMenu arguments.</summary>
    public static MenuItem MakeItem(uint flags, uint idOrPopup, uint newItem, bool wide)
    {
        var it = new MenuItem { Flags = flags };
        if ((flags & MF_POPUP) != 0) { it.Sub = Menu(idOrPopup); it.Id = idOrPopup; }
        else it.Id = idOrPopup;
        if ((flags & (MF_SEPARATOR | MF_BITMAP | MF_OWNERDRAW)) == 0) it.Text = ReadText(newItem, wide);
        return it;
    }

    /// <summary>LoadMenu: parses a MENU resource (standard template, or extended template version 1).</summary>
    public static uint LoadMenuCore(uint hInst, uint name, bool wide)
    {
        var (data, size) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_MENU), Res.Id(name, wide));
        if (data == 0) return Fail(ERROR_RESOURCE_NAME_NOT_FOUND);
        return LoadMenuIndirectCore(data);
    }

    public static uint LoadMenuIndirectCore(uint p)
    {
        ushort version = M.Read16(p), offset = M.Read16(p + 2);
        var menu = NewMenu(false);
        if (version == 1) ParseMenuEx(p + 4 + offset, menu);
        else ParseMenu(p + 4 + offset, menu);
        return menu.Handle;
    }

    static uint ParseMenu(uint p, MenuObject menu)
    {
        while (true)
        {
            ushort flags = M.Read16(p); p += 2;
            uint id = 0;
            if ((flags & MF_POPUP) == 0) { id = M.Read16(p); p += 2; }
            string text = M.ReadUtf16(p);
            p += (uint)(text.Length + 1) * 2;
            var item = new MenuItem { Flags = (uint)flags & ~MF_END, Id = id, Text = text };
            if (text.Length == 0 && id == 0 && (flags & MF_POPUP) == 0) item.Flags |= MF_SEPARATOR;
            if ((flags & MF_POPUP) != 0)
            {
                item.Sub = NewMenu(true);
                item.Id = item.Sub.Handle;
                p = ParseMenu(p, item.Sub);
            }
            menu.Items.Add(item);
            if ((flags & MF_END) != 0) return p;
        }
    }

    static uint ParseMenuEx(uint p, MenuObject menu)
    {
        while (true)
        {
            uint type = M.Read32(p), state = M.Read32(p + 4), id = M.Read32(p + 8);
            ushort resInfo = M.Read16(p + 12);
            p += 14;
            string text = M.ReadUtf16(p);
            p += (uint)(text.Length + 1) * 2;
            p = (p + 3) & ~3u;
            var item = new MenuItem { Flags = type | state, Id = id, Text = text };
            if ((resInfo & 0x01) != 0)
            {
                p += 4; // dwHelpId
                item.Sub = NewMenu(true);
                item.Flags |= MF_POPUP;
                p = ParseMenuEx(p, item.Sub);
            }
            menu.Items.Add(item);
            if ((resInfo & 0x80) != 0) return p;
        }
    }

    // ------------------------------------------------------------------ icons, cursors, accelerators

    /// <summary>An icon or cursor handle (the image itself is not needed headless).</summary>
    public sealed class IconObject { public bool Cursor; public string Name = ""; }

    public sealed class AcceleratorTable { public readonly List<(byte virt, ushort key, ushort cmd)> Entries = []; }

    static readonly Dictionary<(bool, uint), uint> _stockIcons = new();

    /// <summary>LoadIcon/LoadCursor: predefined IDI_*/IDC_* (hInst 0) or a group resource of the module.</summary>
    public static uint LoadIconCore(uint hInst, uint name, bool wide, bool cursor)
    {
        if (hInst == 0 && (name >> 16) == 0)
        {
            if (!_stockIcons.TryGetValue((cursor, name), out uint h) || E.Handles.Get(h) is not IconObject)
                _stockIcons[(cursor, name)] = h = E.Handles.Add(new IconObject { Cursor = cursor, Name = "#" + name });
            return h;
        }
        var id = Res.Id(name, wide);
        ushort type = cursor ? PeResources.RT_GROUP_CURSOR : PeResources.RT_GROUP_ICON;
        if (Res.Find(hInst, ResId.FromId(type), id) == 0) return Fail(ERROR_RESOURCE_NAME_NOT_FOUND);
        return E.Handles.Add(new IconObject { Cursor = cursor, Name = id.ToString() });
    }

    public static uint LoadAcceleratorsCore(uint hInst, uint name, bool wide)
    {
        var (data, size) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_ACCELERATOR), Res.Id(name, wide));
        if (data == 0) return Fail(ERROR_RESOURCE_NAME_NOT_FOUND);
        var t = new AcceleratorTable();
        for (uint p = data; p + 8 <= data + size; p += 8)
        {
            ushort flags = M.Read16(p);
            t.Entries.Add(((byte)flags, M.Read16(p + 2), M.Read16(p + 4)));
            if ((flags & 0x80) != 0) break;
        }
        return E.Handles.Add(t);
    }

    // ------------------------------------------------------------------ strings

    /// <summary>LoadString: strings are stored in blocks of 16 (RT_STRING, name = id / 16 + 1).</summary>
    public static string? LoadStringCore(uint hInst, uint id)
    {
        var (data, size) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_STRING), ResId.FromId((ushort)((id >> 4) + 1)));
        if (data == 0) return null;
        uint p = data;
        for (uint i = 0; i < 16 && p < data + size; i++)
        {
            ushort len = M.Read16(p);
            if (i == (id & 15)) return len == 0 ? null : M.ReadUtf16(p + 2, len);
            p += 2 + (uint)len * 2;
        }
        return null;
    }

    /// <summary>Address of the counted string in the resource (for LoadStringW with cchBufferMax 0).</summary>
    public static (uint ptr, int len) LoadStringPointer(uint hInst, uint id)
    {
        var (data, size) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_STRING), ResId.FromId((ushort)((id >> 4) + 1)));
        if (data == 0) return (0, 0);
        uint p = data;
        for (uint i = 0; i < 16 && p < data + size; i++)
        {
            ushort len = M.Read16(p);
            if (i == (id & 15)) return (p + 2, len);
            p += 2 + (uint)len * 2;
        }
        return (0, 0);
    }

    // ------------------------------------------------------------------ bitmaps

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
            colors = entries * 4 + (compression == 3 && hdr == 40 ? 12 : 0);
        }
        uint pBits = p + hdr + (uint)colors;
        return BitmapFromBits(p, pBits, dibSection);
    }

    static uint BitmapFromBits(uint pbmi, uint pBits, bool dibSection)
    {
        uint compression = M.Read32(pbmi) >= 40 ? M.Read32(pbmi + 16) : 0;
        if (dibSection && compression is 0 or 3) // BI_RGB, BI_BITFIELDS (RLE bitmaps become device-dependent bitmaps)
        {
            uint ppv = E.ProcessHeap.Alloc(4, true);
            try
            {
                uint h = Sharp86.Gdi32.CreateDIBSection.Call(0, pbmi, G.DIB_RGB_COLORS, ppv, 0, 0);
                if (h == 0) return 0;
                bool core = M.Read32(pbmi) == 12;
                int width = core ? M.Read16(pbmi + 4) : (int)M.Read32(pbmi + 4);
                int height = Math.Abs(core ? (short)M.Read16(pbmi + 6) : (int)M.Read32(pbmi + 8));
                int bpp = core ? M.Read16(pbmi + 10) : M.Read16(pbmi + 14);
                int stride = ((width * bpp + 31) / 32) * 4;
                M.Write(M.Read32(ppv), M.ReadBytes(pBits, stride * height));
                return h;
            }
            finally { E.ProcessHeap.Free(ppv); }
        }
        return Sharp86.Gdi32.CreateDIBitmap.Call(G.ScreenDcHandle, pbmi, Sharp86.Gdi32.CreateDIBitmap.CBM_INIT, pBits, pbmi, G.DIB_RGB_COLORS);
    }

    public static uint LoadBitmapCore(uint hInst, uint name, bool wide, bool dibSection = false)
    {
        if (hInst == 0) return Fail(ERROR_RESOURCE_NAME_NOT_FOUND); // OBM_* system bitmaps are not available
        var (data, _) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_BITMAP), Res.Id(name, wide));
        return data == 0 ? Fail(ERROR_RESOURCE_NAME_NOT_FOUND) : BitmapFromPackedDib(data, dibSection);
    }

    /// <summary>Loads a .bmp file into a GDI bitmap.</summary>
    public static uint BitmapFromFile(string winPath, bool dibSection = false)
    {
        string host = E.Paths.ToHost(winPath);
        if (!File.Exists(host)) return Fail(2);
        byte[] file = File.ReadAllBytes(host);
        if (file.Length < 54 || file[0] != 'B' || file[1] != 'M') return Fail(13);
        uint p = E.ProcessHeap.Alloc((uint)file.Length);
        try
        {
            M.Write(p, file.AsSpan(14));
            uint offBits = BitConverter.ToUInt32(file, 10) - 14;
            return BitmapFromBits(p, p + offBits, dibSection);
        }
        finally { E.ProcessHeap.Free(p); }
    }
}
