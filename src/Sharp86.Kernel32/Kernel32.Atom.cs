using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: local and global atoms.</content>
public static partial class Kernel32
{
    public static AtomTable Atoms(bool global)
    {
        string key = global ? "kernel32.globalatoms" : "kernel32.localatoms";
        if (!E.State.TryGetValue(key, out var t))
        {
            E.State[key] = t = new AtomTable();
        }

        return (AtomTable)t;
    }

    /// <summary>Reads an atom name argument: MAKEINTATOM (value below 0x10000) or a string.</summary>
    public static string AtomArg(uint p, bool wide) => (p >> 16) == 0 ? "#" + (p & 0xFFFF) : wide ? U(p) : A(p);

    public static ushort AddAtomCore(uint p, bool wide, bool global)
    {
        string name = AtomArg(p, wide);
        if (name.Length == 0 || name.Length > 255)
        {
            E.LastError = ERROR_INVALID_PARAMETER;
            return 0;
        }

        return Atoms(global).Add(name);
    }

    public static uint GetAtomNameCore(uint atom, uint buf, int size, bool wide, bool global)
    {
        string? n = Atoms(global).Name((ushort)atom);
        if (n == null || size <= 0)
        {
            return Fail(ERROR_INVALID_HANDLE);
        }

        if (n.Length > size - 1)
        {
            n = n[..(size - 1)];
        }

        if (wide)
        {
            M.WriteUtf16(buf, n);
        }
        else
        {
            E.WriteAnsiString(buf, n);
        }

        return (uint)n.Length;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>AddAtomA, AddAtomW: adds a string to the local atom table.</summary>
    [ExportAnsiAndWide]
    public static uint AddAtom(uint name, bool wide) => AddAtomCore(name, wide, false);

    /// <summary>Decrements the reference count of an atom (returns 0 on success).</summary>
    [Export]
    public static uint DeleteAtom(uint atom) => Atoms(false).Delete((ushort)atom) ? 0u : atom;

    /// <summary>FindAtomA, FindAtomW: looks up a string in the local atom table.</summary>
    [ExportAnsiAndWide]
    public static uint FindAtom(uint name, bool wide)
    {
        var atom = Atoms(false).Find(AtomArg(name, wide));
        if (atom == 0)
        {
            E.LastError = ERROR_FILE_NOT_FOUND;
        }

        return atom;
    }

    /// <summary>GetAtomNameA, GetAtomNameW: returns the string of an atom.</summary>
    [ExportAnsiAndWide]
    public static uint GetAtomName(uint atom, uint buf, int size, bool wide) => GetAtomNameCore(atom, buf, size, wide, false);

    /// <summary>GlobalAddAtomA, GlobalAddAtomW: adds a string to the global atom table (reference counted).</summary>
    [ExportAnsiAndWide]
    public static uint GlobalAddAtom(uint name, bool wide) => AddAtomCore(name, wide, true);

    /// <summary>Decrements the reference count of an atom (returns 0 on success).</summary>
    [Export]
    public static uint GlobalDeleteAtom(uint atom) => Atoms(true).Delete((ushort)atom) ? 0u : atom;

    /// <summary>GlobalFindAtomA, GlobalFindAtomW: looks up a string in the global atom table.</summary>
    [ExportAnsiAndWide]
    public static uint GlobalFindAtom(uint name, bool wide)
    {
        var atom = Atoms(true).Find(AtomArg(name, wide));
        if (atom == 0)
        {
            E.LastError = ERROR_FILE_NOT_FOUND;
        }

        return atom;
    }

    /// <summary>GlobalGetAtomNameA, GlobalGetAtomNameW: returns the string of an atom.</summary>
    [ExportAnsiAndWide]
    public static uint GlobalGetAtomName(uint atom, uint buf, int size, bool wide) => GetAtomNameCore(atom, buf, size, wide, true);

    /// <summary>Initializes the local atom table.</summary>
    [Export]
    public static bool InitAtomTable(uint size) => true;

    public sealed class AtomTable
    {
        public readonly Dictionary<ushort, (string Name, int Refs)> Atoms = new();
        public ushort Next = 0xC000;

        public ushort Add(string name)
        {
            if (name.StartsWith('#') && ushort.TryParse(name.AsSpan(1), out ushort id) && id is > 0 and < 0xC000)
            {
                return id;
            }

            foreach (var (a, e) in this.Atoms)
                if (string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    this.Atoms[a] = (e.Name, e.Refs + 1);
                    return a;
                }

            ushort atom = this.Next++;
            this.Atoms[atom] = (name, 1);
            return atom;
        }

        public ushort Find(string name)
        {
            if (name.StartsWith('#') && ushort.TryParse(name.AsSpan(1), out ushort id) && id is > 0 and < 0xC000)
            {
                return id;
            }

            foreach (var (a, e) in this.Atoms) if (string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return a;
            }

            return 0;
        }

        public string? Name(ushort atom) => atom < 0xC000 ? (atom == 0 ? null : "#" + atom) : this.Atoms.TryGetValue(atom, out var e) ? e.Name : null;

        public bool Delete(ushort atom)
        {
            if (atom < 0xC000)
            {
                return atom != 0;
            }

            if (!this.Atoms.TryGetValue(atom, out var e))
            {
                return false;
            }

            if (e.Refs <= 1)
            {
                this.Atoms.Remove(atom);
            }
            else
            {
                this.Atoms[atom] = (e.Name, e.Refs - 1);
            }

            return true;
        }
    }
}
