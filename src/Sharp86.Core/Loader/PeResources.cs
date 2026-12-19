using Sharp86.Core;

namespace Sharp86.Loader;

/// <summary>
/// A resource type or name as Windows passes it: an integer ID (MAKEINTRESOURCE, pointer value
/// below 0x10000) or a string. A string of the form "#123" means ID 123.
/// </summary>
/// <param name="Id">The integer ID; 0 for a string.</param>
/// <param name="Name">The string; null for an integer ID.</param>
public readonly record struct ResId(ushort Id, string? Name)
{
    /// <summary>Gets a value indicating whether this is an integer ID and not a string.</summary>
    public bool IsId => this.Name == null;

    /// <summary>Creates an integer ID.</summary>
    /// <param name="id">The ID.</param>
    /// <returns>The new ID.</returns>
    public static ResId FromId(ushort id) => new(id, null);

    /// <summary>Creates an ID from a string; "#123" becomes the integer ID 123.</summary>
    /// <param name="s">The name, or "#" and a number.</param>
    /// <returns>The new ID.</returns>
    public static ResId FromString(string s) =>
        s.StartsWith('#') && ushort.TryParse(s.AsSpan(1), out ushort id) ? new(id, null) : new(0, s);

    /// <summary>Reads a resource name argument from guest memory (ANSI or UTF-16).</summary>
    /// <param name="mem">The guest memory.</param>
    /// <param name="p">Pointer to the name, or an integer ID below 0x10000.</param>
    /// <param name="wide">The name is UTF-16 instead of ANSI.</param>
    /// <param name="readAnsi">Reads an ANSI string at a guest address.</param>
    /// <returns>The type or name.</returns>
    public static ResId Read(Memory mem, uint p, bool wide, Func<uint, string> readAnsi) =>
        (p >> 16) == 0 ? FromId((ushort)p) : FromString(wide ? mem.ReadUtf16(p) : readAnsi(p));

    /// <summary>Formats the ID as its name, or as "#" and the number.</summary>
    /// <returns>The name or number as text.</returns>
    public override string ToString() => this.Name ?? "#" + this.Id;
}

/// <summary>
/// Reads the resource section (.rsrc) of a module that is mapped into guest memory.
/// The tree has three levels: type → name → language; leaves are IMAGE_RESOURCE_DATA_ENTRY.
/// </summary>
public static class PeResources
{
    /// <summary>Well-known resource types (RT_*).</summary>
    public const ushort RT_CURSOR = 1;

    /// <summary>Bitmap (without file header).</summary>
    public const ushort RT_BITMAP = 2;

    /// <summary>Single image of an icon.</summary>
    public const ushort RT_ICON = 3;

    /// <summary>Menu.</summary>
    public const ushort RT_MENU = 4;

    /// <summary>Dialog box.</summary>
    public const ushort RT_DIALOG = 5;

    /// <summary>Block of 16 strings (string table).</summary>
    public const ushort RT_STRING = 6;

    /// <summary>Keyboard shortcuts (accelerator table).</summary>
    public const ushort RT_ACCELERATOR = 9;

    /// <summary>Raw data defined by the program.</summary>
    public const ushort RT_RCDATA = 10;

    /// <summary>Directory of the images of a cursor.</summary>
    public const ushort RT_GROUP_CURSOR = 12;

    /// <summary>Directory of the images of an icon.</summary>
    public const ushort RT_GROUP_ICON = 14;

    /// <summary>Version information.</summary>
    public const ushort RT_VERSION = 16;

    /// <summary>Side-by-side manifest (XML).</summary>
    public const ushort RT_MANIFEST = 24;

    /// <summary>Finds the resource directory of a module.</summary>
    /// <param name="mem">The guest memory.</param>
    /// <param name="moduleBase">Load address of the module.</param>
    /// <returns>Guest address and size, or (0, 0) if the module has none.</returns>
    public static (uint root, uint size) Directory(Memory mem, uint moduleBase)
    {
        if (mem.Read16(moduleBase) != 0x5A4D)
        {
            return (0, 0);
        }

        uint nt = moduleBase + mem.Read32(moduleBase + 0x3C);
        if (mem.Read32(nt) != 0x4550)
        {
            return (0, 0);
        }

        uint opt = nt + 24;
        if (mem.Read16(opt) != 0x10B || mem.Read32(opt + 92) <= 2)
        {
            return (0, 0);
        }

        uint rva = mem.Read32(opt + 96 + (2 * 8)), size = mem.Read32(opt + 96 + (2 * 8) + 4);
        return rva == 0 ? (0, 0) : (moduleBase + rva, size);
    }

    /// <summary>Finds a resource. <paramref name="lang"/> 0 picks the first language.</summary>
    /// <param name="mem">The guest memory.</param>
    /// <param name="moduleBase">Load address of the module.</param>
    /// <param name="type">Resource type.</param>
    /// <param name="name">Name or ID of the resource.</param>
    /// <param name="lang">Language ID; a missing language also gives the first one.</param>
    /// <returns>Guest address of the IMAGE_RESOURCE_DATA_ENTRY (the HRSRC), or 0 if the resource is missing.</returns>
    public static uint Find(Memory mem, uint moduleBase, ResId type, ResId name, ushort lang = 0)
    {
        var (root, _) = Directory(mem, moduleBase);
        if (root == 0)
        {
            return 0;
        }

        uint dir = FindEntry(mem, root, root, type, dirWanted: true);
        if (dir == 0)
        {
            return 0;
        }

        dir = FindEntry(mem, root, dir, name, dirWanted: true);
        if (dir == 0)
        {
            return 0;
        }

        uint leaf = lang != 0 ? FindEntry(mem, root, dir, ResId.FromId(lang), dirWanted: false) : 0;
        if (leaf == 0)
        {
            leaf = FirstLeaf(mem, root, dir);
        }

        return leaf;
    }

    /// <summary>Locates the data of a resource found with <see cref="Find"/>.</summary>
    /// <param name="mem">The guest memory.</param>
    /// <param name="moduleBase">Load address of the module.</param>
    /// <param name="dataEntry">Address returned by <see cref="Find"/>; 0 gives (0, 0).</param>
    /// <returns>Guest address and size of the data.</returns>
    public static (uint data, uint size) Data(Memory mem, uint moduleBase, uint dataEntry) =>
        dataEntry == 0 ? (0, 0) : (moduleBase + mem.Read32(dataEntry), mem.Read32(dataEntry + 4));

    /// <summary>Lists all names (IDs or strings) of one resource type, in directory order.</summary>
    /// <param name="mem">The guest memory.</param>
    /// <param name="moduleBase">Load address of the module.</param>
    /// <param name="type">Resource type.</param>
    /// <returns>The names; empty if there are none.</returns>
    public static List<ResId> Names(Memory mem, uint moduleBase, ResId type)
    {
        var result = new List<ResId>();
        var (root, _) = Directory(mem, moduleBase);
        if (root == 0)
        {
            return result;
        }

        uint dir = FindEntry(mem, root, root, type, dirWanted: true);
        if (dir == 0)
        {
            return result;
        }

        foreach (var (id, _) in Entries(mem, root, dir)) result.Add(id);
        return result;
    }

    /// <summary>Lists the languages of one resource.</summary>
    /// <param name="mem">The guest memory.</param>
    /// <param name="moduleBase">Load address of the module.</param>
    /// <param name="type">Resource type.</param>
    /// <param name="name">Name or ID of the resource.</param>
    /// <returns>The language IDs; empty if the resource is missing.</returns>
    public static List<ushort> Languages(Memory mem, uint moduleBase, ResId type, ResId name)
    {
        var result = new List<ushort>();
        var (root, _) = Directory(mem, moduleBase);
        if (root == 0)
        {
            return result;
        }

        uint dir = FindEntry(mem, root, root, type, dirWanted: true);
        if (dir != 0)
        {
            dir = FindEntry(mem, root, dir, name, dirWanted: true);
        }

        if (dir == 0)
        {
            return result;
        }

        foreach (var (id, _) in Entries(mem, root, dir)) if (id.IsId)
        {
            result.Add(id.Id);
        }

        return result;
    }

    /// <summary>Lists all resource types of a module.</summary>
    /// <param name="mem">The guest memory.</param>
    /// <param name="moduleBase">Load address of the module.</param>
    /// <returns>The types; empty if the module has no resources.</returns>
    public static List<ResId> Types(Memory mem, uint moduleBase)
    {
        var (root, _) = Directory(mem, moduleBase);
        return root == 0 ? [] : Entries(mem, root, root).Select(e => e.id).ToList();
    }

    private static IEnumerable<(ResId id, uint target)> Entries(Memory mem, uint root, uint dir)
    {
        int count = mem.Read16(dir + 12) + mem.Read16(dir + 14);
        for (int i = 0; i < count; i++)
        {
            uint e = dir + 16 + ((uint)i * 8);
            uint nameField = mem.Read32(e), target = mem.Read32(e + 4);
            ResId id;
            if ((nameField & 0x80000000) != 0)
            {
                uint s = root + (nameField & 0x7FFFFFFF);
                id = new ResId(0, mem.ReadUtf16(s + 2, mem.Read16(s)));
            }
            else
            {
                id = ResId.FromId((ushort)nameField);
            }

            yield return (id, target);
        }
    }

    private static uint FindEntry(Memory mem, uint root, uint dir, ResId wanted, bool dirWanted)
    {
        foreach (var (id, target) in Entries(mem, root, dir))
        {
            bool match = wanted.IsId
                ? id.IsId && id.Id == wanted.Id
                : !id.IsId && string.Equals(id.Name, wanted.Name, StringComparison.OrdinalIgnoreCase);
            if (!match)
            {
                continue;
            }

            bool isDir = (target & 0x80000000) != 0;
            if (isDir != dirWanted)
            {
                return 0;
            }

            return root + (target & 0x7FFFFFFF);
        }

        return 0;
    }

    private static uint FirstLeaf(Memory mem, uint root, uint dir)
    {
        foreach (var (_, target) in Entries(mem, root, dir))
            return (target & 0x80000000) != 0 ? FirstLeaf(mem, root, root + (target & 0x7FFFFFFF)) : root + target;
        return 0;
    }
}
