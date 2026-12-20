using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: loading menus from templates and resources.</content>
public static partial class User32
{
    /// <summary>LoadMenu: parses a MENU resource (standard template, or extended template version 1).</summary>
    public static uint LoadMenuCore(uint hInst, uint name, bool wide)
    {
        var (data, size) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_MENU), Res.Id(name, wide));
        if (data == 0)
        {
            return Fail(ERROR_RESOURCE_NAME_NOT_FOUND);
        }

        return LoadMenuIndirectCore(data);
    }

    public static uint LoadMenuIndirectCore(uint p)
    {
        ushort version = M.Read16(p), offset = M.Read16(p + 2);
        var menu = NewMenu(false);
        if (version == 1)
        {
            ParseMenuEx(p + 4 + offset, menu);
        }
        else
        {
            ParseMenu(p + 4 + offset, menu);
        }

        return menu.Handle;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Loads a menu from the module's resources.</summary>
    [Export]
    public static uint LoadMenuA(uint hInstance, uint name) => LoadMenuCore(hInstance, name, false);

    /// <summary>Creates a menu from a menu template in memory.</summary>
    [Export]
    public static uint LoadMenuIndirectA(uint template) => LoadMenuIndirectCore(template);

    /// <summary>Creates a menu from a menu template in memory.</summary>
    [Export]
    public static uint LoadMenuIndirectW(uint template) => LoadMenuIndirectCore(template);

    /// <summary>Loads a menu from the module's resources.</summary>
    [Export]
    public static uint LoadMenuW(uint hInstance, uint name) => LoadMenuCore(hInstance, name, true);

    // ------------------------------------------------------------------ private helpers

    private static uint ParseMenu(uint p, MenuObject menu)
    {
        while (true)
        {
            ushort flags = M.Read16(p);
            p += 2;
            uint id = 0;
            if ((flags & MF_POPUP) == 0)
            {
                id = M.Read16(p);
                p += 2;
            }

            string text = M.ReadUtf16(p);
            p += (uint)(text.Length + 1) * 2;
            var item = new MenuItem { Flags = (uint)flags & ~MF_END, Id = id, Text = text };
            if (text.Length == 0 && id == 0 && (flags & MF_POPUP) == 0)
            {
                item.Flags |= MF_SEPARATOR;
            }

            if ((flags & MF_POPUP) != 0)
            {
                item.Sub = NewMenu(true);
                item.Id = item.Sub.Handle;
                p = ParseMenu(p, item.Sub);
            }

            menu.Items.Add(item);
            if ((flags & MF_END) != 0)
            {
                return p;
            }
        }
    }

    private static uint ParseMenuEx(uint p, MenuObject menu)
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
            if ((resInfo & 0x80) != 0)
            {
                return p;
            }
        }
    }
}
