using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>advapi32.dll: the registry (Reg* functions).</summary>
public static partial class Advapi32
{
    /// <summary>An open registry key handle.</summary>
    public sealed class RegKey
    {
        public required string Path;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint RegCloseKey(uint h)
    {
        if (h < 0x80000000)
        {
            E.Handles.Close(h);
        }

        return 0;
    }

    [Export]
    public static uint RegCreateKeyA(uint h, uint sub, uint phk) => Open(h, A(sub), phk, true);

    [Export]
    public static uint RegCreateKeyExA(uint h, uint sub, uint res, uint cls, uint opt, uint sam, uint sa, uint phk, uint disp)
    {
        if (disp != 0)
        {
            M.Write32(disp, 1);
        }

        return Open(h, A(sub), phk, true);
    }

    [Export]
    public static uint RegCreateKeyExW(uint h, uint sub, uint res, uint cls, uint opt, uint sam, uint sa, uint phk, uint disp)
    {
        if (disp != 0)
        {
            M.Write32(disp, 1);
        }

        return Open(h, U(sub), phk, true);
    }

    [Export]
    public static uint RegCreateKeyW(uint h, uint sub, uint phk) => Open(h, U(sub), phk, true);

    [Export]
    public static uint RegDeleteKeyA(uint h, uint sub) => Store.Remove(KeyPath(h) + "\\" + A(sub)) ? 0 : ERROR_FILE_NOT_FOUND;

    [Export]
    public static uint RegDeleteKeyW(uint h, uint sub) => Store.Remove(KeyPath(h) + "\\" + U(sub)) ? 0 : ERROR_FILE_NOT_FOUND;

    [Export]
    public static uint RegDeleteValueA(uint h, uint name)
    {
        var p = KeyPath(h);
        return p != null && Store.TryGetValue(p, out var v) && v.Remove(A(name)) ? 0 : ERROR_FILE_NOT_FOUND;
    }

    [Export]
    public static uint RegDeleteValueW(uint h, uint name)
    {
        var p = KeyPath(h);
        return p != null && Store.TryGetValue(p, out var v) && v.Remove(U(name)) ? 0 : ERROR_FILE_NOT_FOUND;
    }

    /// <summary>Returns the name of a subkey by index.</summary>
    [Export]
    public static uint RegEnumKeyA(uint hKey, uint index, uint buf, uint size) => EnumKey(hKey, index, buf, size, false, out _);

    /// <summary>Returns the name of a subkey by index.</summary>
    [Export]
    public static uint RegEnumKeyExA(uint hKey, uint index, uint buf, uint pLen, uint reserved, uint cls, uint pClsLen, uint lastWrite)
    {
        if (pLen == 0)
        {
            return ERROR_INVALID_PARAMETER;
        }

        uint r = EnumKey(hKey, index, buf, M.Read32(pLen), false, out int length);
        if (r == 0 || r == ERROR_MORE_DATA)
        {
            M.Write32(pLen, (uint)length);
        }

        if (r == 0)
        {
            if (pClsLen != 0)
            {
                M.Write32(pClsLen, 0);
            }

            if (cls != 0)
            {
                M.Write8(cls, 0);
            }

            if (lastWrite != 0)
            {
                M.Write64(lastWrite, ToFileTime(DateTime.UtcNow));
            }
        }

        return r;
    }

    /// <summary>Returns the name of a subkey by index.</summary>
    [Export]
    public static uint RegEnumKeyExW(uint hKey, uint index, uint buf, uint pLen, uint reserved, uint cls, uint pClsLen, uint lastWrite)
    {
        if (pLen == 0)
        {
            return ERROR_INVALID_PARAMETER;
        }

        uint r = EnumKey(hKey, index, buf, M.Read32(pLen), true, out int length);
        if (r == 0 || r == ERROR_MORE_DATA)
        {
            M.Write32(pLen, (uint)length);
        }

        if (r == 0)
        {
            if (pClsLen != 0)
            {
                M.Write32(pClsLen, 0);
            }

            if (cls != 0)
            {
                M.Write16(cls, 0);
            }

            if (lastWrite != 0)
            {
                M.Write64(lastWrite, ToFileTime(DateTime.UtcNow));
            }
        }

        return r;
    }

    /// <summary>Returns the name of a subkey by index.</summary>
    [Export]
    public static uint RegEnumKeyW(uint hKey, uint index, uint buf, uint size) => EnumKey(hKey, index, buf, size, true, out _);

    [Export]
    public static uint RegEnumValueA(uint h, uint i, uint name, uint pLen, uint res, uint pType, uint data, uint pSize) => ERROR_NO_MORE_ITEMS;

    [Export]
    public static uint RegEnumValueW(uint h, uint i, uint name, uint pLen, uint res, uint pType, uint data, uint pSize) => ERROR_NO_MORE_ITEMS;

    [Export]
    public static uint RegFlushKey(uint h) => 0;

    [Export]
    public static uint RegGetValueA(uint h, uint sub, uint name, uint flags, uint pType, uint data, uint pSize) => ERROR_FILE_NOT_FOUND;

    [Export]
    public static uint RegGetValueW(uint h, uint sub, uint name, uint flags, uint pType, uint data, uint pSize) => ERROR_FILE_NOT_FOUND;

    [Export]
    public static uint RegOpenKeyA(uint h, uint sub, uint phk) => Open(h, A(sub), phk, false);

    [Export]
    public static uint RegOpenKeyExA(uint h, uint sub, uint opt, uint sam, uint phk) => Open(h, A(sub), phk, false);

    [Export]
    public static uint RegOpenKeyExW(uint h, uint sub, uint opt, uint sam, uint phk) => Open(h, U(sub), phk, false);

    [Export]
    public static uint RegOpenKeyW(uint h, uint sub, uint phk) => Open(h, U(sub), phk, false);

    [Export]
    public static uint RegQueryInfoKeyA(uint h, uint c, uint pc, uint r, uint sk, uint msk, uint mc, uint v, uint mvn, uint mvd, uint sd, uint ft)
    {
        foreach (var p in new[]
        {
            sk,
            msk,
            mc,
            v,
            mvn,
            mvd,
            sd,
        }

        )
        {
            if (p != 0)
            {
                M.Write32(p, 0);
            }
        }

        return 0;
    }

    [Export]
    public static uint RegQueryInfoKeyW(uint h, uint c, uint pc, uint r, uint sk, uint msk, uint mc, uint v, uint mvn, uint mvd, uint sd, uint ft) => RegQueryInfoKeyA(h, c, pc, r, sk, msk, mc, v, mvn, mvd, sd, ft);

    /// <summary>Reads the default (unnamed) string value of a key or subkey (Windows 3.1 API).</summary>
    [Export]
    public static uint RegQueryValueA(uint hKey, uint subKey, uint data, uint pSize)
    {
        uint key = hKey;
        if (subKey != 0 && A(subKey).Length > 0)
        {
            uint phk = E.ProcessHeap.Alloc(4);
            uint r = Open(hKey, A(subKey), phk, false);
            key = M.Read32(phk);
            E.ProcessHeap.Free(phk);
            if (r != 0)
            {
                return r;
            }
        }

        try
        {
            string? path = KeyPath(key);
            if (path == null)
            {
                return ERROR_INVALID_HANDLE;
            }

            if (Store.TryGetValue(path, out var vals) && vals.ContainsKey(string.Empty))
            {
                return Query(key, string.Empty, 0, data, pSize, false);
            }

            // a key without a default value returns an empty string
            uint need = 1u;
            if (pSize != 0)
            {
                uint size = M.Read32(pSize);
                M.Write32(pSize, need);
                if (data != 0 && size < need)
                {
                    return ERROR_MORE_DATA;
                }
            }

            if (data != 0)
            {
                M.Write8(data, 0);
            }

            return 0;
        }
        finally
        {
            if (key != hKey)
            {
                E.Handles.Close(key);
            }
        }
    }

    [Export]
    public static uint RegQueryValueExA(uint h, uint name, uint res, uint pType, uint data, uint pSize) => Query(h, A(name), pType, data, pSize, false);

    [Export]
    public static uint RegQueryValueExW(uint h, uint name, uint res, uint pType, uint data, uint pSize) => Query(h, U(name), pType, data, pSize, true);

    /// <summary>Reads the default (unnamed) string value of a key or subkey (Windows 3.1 API).</summary>
    [Export]
    public static uint RegQueryValueW(uint hKey, uint subKey, uint data, uint pSize)
    {
        uint key = hKey;
        if (subKey != 0 && U(subKey).Length > 0)
        {
            uint phk = E.ProcessHeap.Alloc(4);
            uint r = Open(hKey, U(subKey), phk, false);
            key = M.Read32(phk);
            E.ProcessHeap.Free(phk);
            if (r != 0)
            {
                return r;
            }
        }

        try
        {
            string? path = KeyPath(key);
            if (path == null)
            {
                return ERROR_INVALID_HANDLE;
            }

            if (Store.TryGetValue(path, out var vals) && vals.ContainsKey(string.Empty))
            {
                return Query(key, string.Empty, 0, data, pSize, true);
            }

            // a key without a default value returns an empty string
            uint need = 2u;
            if (pSize != 0)
            {
                uint size = M.Read32(pSize);
                M.Write32(pSize, need);
                if (data != 0 && size < need)
                {
                    return ERROR_MORE_DATA;
                }
            }

            if (data != 0)
            {
                M.Write16(data, 0);
            }

            return 0;
        }
        finally
        {
            if (key != hKey)
            {
                E.Handles.Close(key);
            }
        }
    }

    /// <summary>Sets the default (unnamed) string value of a key or subkey (Windows 3.1 API).</summary>
    [Export]
    public static uint RegSetValueA(uint hKey, uint subKey, uint type, uint data, uint size)
    {
        if (type != 1)
        {
            return ERROR_INVALID_PARAMETER; // REG_SZ only
        }

        uint key = hKey;
        if (subKey != 0 && A(subKey).Length > 0)
        {
            uint phk = E.ProcessHeap.Alloc(4);
            uint r = Open(hKey, A(subKey), phk, true);
            key = M.Read32(phk);
            E.ProcessHeap.Free(phk);
            if (r != 0)
            {
                return r;
            }
        }

        string text = A(data);
        uint tmp = E.ProcessHeap.Alloc((uint)text.Length + 1);
        E.WriteAnsiString(tmp, text);
        uint result = Set(key, string.Empty, 1, tmp, (uint)(text.Length + 1) * 1u, false);
        E.ProcessHeap.Free(tmp);
        if (key != hKey)
        {
            E.Handles.Close(key);
        }

        return result;
    }

    [Export]
    public static uint RegSetValueExA(uint h, uint name, uint res, uint type, uint data, uint size) => Set(h, A(name), type, data, size, false);

    [Export]
    public static uint RegSetValueExW(uint h, uint name, uint res, uint type, uint data, uint size) => Set(h, U(name), type, data, size, true);

    /// <summary>Sets the default (unnamed) string value of a key or subkey (Windows 3.1 API).</summary>
    [Export]
    public static uint RegSetValueW(uint hKey, uint subKey, uint type, uint data, uint size)
    {
        if (type != 1)
        {
            return ERROR_INVALID_PARAMETER; // REG_SZ only
        }

        uint key = hKey;
        if (subKey != 0 && U(subKey).Length > 0)
        {
            uint phk = E.ProcessHeap.Alloc(4);
            uint r = Open(hKey, U(subKey), phk, true);
            key = M.Read32(phk);
            E.ProcessHeap.Free(phk);
            if (r != 0)
            {
                return r;
            }
        }

        string text = U(data);
        uint tmp = E.AllocUtf16(text);

        uint result = Set(key, string.Empty, 1, tmp, (uint)(text.Length + 1) * 2u, true);
        E.ProcessHeap.Free(tmp);
        if (key != hKey)
        {
            E.Handles.Close(key);
        }

        return result;
    }
}
