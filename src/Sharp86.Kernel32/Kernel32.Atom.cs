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

    /// <summary>Adds a string to the local atom table.</summary>
    [Export]
    public static uint AddAtomA(uint name) => AddAtomCore(name, false, false);

    /// <summary>Adds a string to the local atom table.</summary>
    [Export]
    public static uint AddAtomW(uint name) => AddAtomCore(name, true, false);

    /// <summary>Decrements the reference count of an atom (returns 0 on success).</summary>
    [Export]
    public static uint DeleteAtom(uint atom) => Atoms(false).Delete((ushort)atom) ? 0u : atom;

    /// <summary>Looks up a string in the local atom table.</summary>
    [Export]
    public static uint FindAtomA(uint name)
    {
        var atom = Atoms(false).Find(AtomArg(name, false));
        if (atom == 0)
        {
            E.LastError = ERROR_FILE_NOT_FOUND;
        }

        return atom;
    }

    /// <summary>Looks up a string in the local atom table.</summary>
    [Export]
    public static uint FindAtomW(uint name)
    {
        var atom = Atoms(false).Find(AtomArg(name, true));
        if (atom == 0)
        {
            E.LastError = ERROR_FILE_NOT_FOUND;
        }

        return atom;
    }

    /// <summary>Returns the string of an atom.</summary>
    [Export]
    public static uint GetAtomNameA(uint atom, uint buf, int size) => GetAtomNameCore(atom, buf, size, false, false);

    /// <summary>Returns the string of an atom.</summary>
    [Export]
    public static uint GetAtomNameW(uint atom, uint buf, int size) => GetAtomNameCore(atom, buf, size, true, false);

    /// <summary>Adds a string to the global atom table (reference counted).</summary>
    [Export]
    public static uint GlobalAddAtomA(uint name) => AddAtomCore(name, false, true);

    /// <summary>Adds a string to the global atom table (reference counted).</summary>
    [Export]
    public static uint GlobalAddAtomW(uint name) => AddAtomCore(name, true, true);

    /// <summary>Decrements the reference count of an atom (returns 0 on success).</summary>
    [Export]
    public static uint GlobalDeleteAtom(uint atom) => Atoms(true).Delete((ushort)atom) ? 0u : atom;

    /// <summary>Looks up a string in the global atom table.</summary>
    [Export]
    public static uint GlobalFindAtomA(uint name)
    {
        var atom = Atoms(true).Find(AtomArg(name, false));
        if (atom == 0)
        {
            E.LastError = ERROR_FILE_NOT_FOUND;
        }

        return atom;
    }

    /// <summary>Looks up a string in the global atom table.</summary>
    [Export]
    public static uint GlobalFindAtomW(uint name)
    {
        var atom = Atoms(true).Find(AtomArg(name, true));
        if (atom == 0)
        {
            E.LastError = ERROR_FILE_NOT_FOUND;
        }

        return atom;
    }

    /// <summary>Returns the string of an atom.</summary>
    [Export]
    public static uint GlobalGetAtomNameA(uint atom, uint buf, int size) => GetAtomNameCore(atom, buf, size, false, true);

    /// <summary>Returns the string of an atom.</summary>
    [Export]
    public static uint GlobalGetAtomNameW(uint atom, uint buf, int size) => GetAtomNameCore(atom, buf, size, true, true);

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
