using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>advapi32.dll: the registry (Reg* functions).</content>
public static partial class Advapi32
{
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

    /// <summary>RegCreateKeyA, RegCreateKeyW: opens a key and creates it if necessary (Windows 3.1 API).</summary>
    [ExportAnsiAndWide]
    public static uint RegCreateKey(uint h, uint sub, uint phk, bool wide) => Open(h, Utf16OrAnsi(sub, wide), phk, true);

    /// <summary>RegCreateKeyExA, RegCreateKeyExW: opens a key and creates it if necessary.</summary>
    [ExportAnsiAndWide]
    public static uint RegCreateKeyEx(uint h, uint sub, uint res, uint cls, uint opt, uint sam, uint sa, uint phk, uint disp, bool wide)
    {
        if (disp != 0)
        {
            M.Write32(disp, 1);
        }

        return Open(h, Utf16OrAnsi(sub, wide), phk, true);
    }

    /// <summary>RegDeleteKeyA, RegDeleteKeyW: deletes a key.</summary>
    [ExportAnsiAndWide]
    public static uint RegDeleteKey(uint h, uint sub, bool wide) => Store.Remove(KeyPath(h) + "\\" + Utf16OrAnsi(sub, wide)) ? 0 : ERROR_FILE_NOT_FOUND;

    /// <summary>RegDeleteValueA, RegDeleteValueW: deletes a value of a key.</summary>
    [ExportAnsiAndWide]
    public static uint RegDeleteValue(uint h, uint name, bool wide)
    {
        var p = KeyPath(h);
        return p != null && Store.TryGetValue(p, out var v) && v.Remove(Utf16OrAnsi(name, wide)) ? 0 : ERROR_FILE_NOT_FOUND;
    }

    /// <summary>RegEnumKeyA, RegEnumKeyW: returns the name of a subkey by index.</summary>
    [ExportAnsiAndWide]
    public static uint RegEnumKey(uint hKey, uint index, uint buf, uint size, bool wide) => EnumKey(hKey, index, buf, size, wide, out _);

    /// <summary>RegEnumKeyExA, RegEnumKeyExW: returns the name of a subkey by index.</summary>
    [ExportAnsiAndWide]
    public static uint RegEnumKeyEx(uint hKey, uint index, uint buf, uint pLen, uint reserved, uint cls, uint pClsLen, uint lastWrite, bool wide)
    {
        if (pLen == 0)
        {
            return ERROR_INVALID_PARAMETER;
        }

        uint r = EnumKey(hKey, index, buf, M.Read32(pLen), wide, out int length);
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
                WriteString(cls, string.Empty, wide);
            }

            if (lastWrite != 0)
            {
                M.Write64(lastWrite, ToFileTime(DateTime.UtcNow));
            }
        }

        return r;
    }

    /// <summary>RegEnumValueA, RegEnumValueW: returns a value by index. Stub: there are no values.</summary>
    [ExportAnsiAndWide]
    public static uint RegEnumValue(uint h, uint i, uint name, uint pLen, uint res, uint pType, uint data, uint pSize) => ERROR_NO_MORE_ITEMS;

    [Export]
    public static uint RegFlushKey(uint h) => 0;

    /// <summary>RegGetValueA, RegGetValueW: reads a value of a key or subkey. Stub: the value does not exist.</summary>
    [ExportAnsiAndWide]
    public static uint RegGetValue(uint h, uint sub, uint name, uint flags, uint pType, uint data, uint pSize) => ERROR_FILE_NOT_FOUND;

    /// <summary>RegOpenKeyA, RegOpenKeyW: opens a key (Windows 3.1 API).</summary>
    [ExportAnsiAndWide]
    public static uint RegOpenKey(uint h, uint sub, uint phk, bool wide) => Open(h, Utf16OrAnsi(sub, wide), phk, false);

    /// <summary>RegOpenKeyExA, RegOpenKeyExW: opens a key.</summary>
    [ExportAnsiAndWide]
    public static uint RegOpenKeyEx(uint h, uint sub, uint opt, uint sam, uint phk, bool wide) => Open(h, Utf16OrAnsi(sub, wide), phk, false);

    /// <summary>RegQueryInfoKeyA, RegQueryInfoKeyW: returns the number and sizes of subkeys and values. Stub: all 0.</summary>
    [ExportAnsiAndWide]
    public static uint RegQueryInfoKey(uint h, uint c, uint pc, uint r, uint sk, uint msk, uint mc, uint v, uint mvn, uint mvd, uint sd, uint ft)
    {
        foreach (var p in new[] { sk, msk, mc, v, mvn, mvd, sd })
        {
            if (p != 0)
            {
                M.Write32(p, 0);
            }
        }

        return 0;
    }

    /// <summary>RegQueryValueA, RegQueryValueW: reads the default (unnamed) string value of a key or subkey (Windows 3.1 API).</summary>
    [ExportAnsiAndWide]
    public static uint RegQueryValue(uint hKey, uint subKey, uint data, uint pSize, bool wide)
    {
        uint key = hKey;
        if (subKey != 0 && Utf16OrAnsi(subKey, wide).Length > 0)
        {
            uint phk = E.ProcessHeap.Alloc(4);
            uint r = Open(hKey, Utf16OrAnsi(subKey, wide), phk, false);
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
                return Query(key, string.Empty, 0, data, pSize, wide);
            }

            // a key without a default value returns an empty string
            uint need = CharSize(wide);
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
                WriteString(data, string.Empty, wide);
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

    /// <summary>RegQueryValueExA, RegQueryValueExW: reads a value of a key.</summary>
    [ExportAnsiAndWide]
    public static uint RegQueryValueEx(uint h, uint name, uint res, uint pType, uint data, uint pSize, bool wide) => Query(h, Utf16OrAnsi(name, wide), pType, data, pSize, wide);

    /// <summary>RegSetValueA, RegSetValueW: sets the default (unnamed) string value of a key or subkey (Windows 3.1 API).</summary>
    [ExportAnsiAndWide]
    public static uint RegSetValue(uint hKey, uint subKey, uint type, uint data, uint size, bool wide)
    {
        if (type != 1)
        {
            return ERROR_INVALID_PARAMETER; // REG_SZ only
        }

        uint key = hKey;
        if (subKey != 0 && Utf16OrAnsi(subKey, wide).Length > 0)
        {
            uint phk = E.ProcessHeap.Alloc(4);
            uint r = Open(hKey, Utf16OrAnsi(subKey, wide), phk, true);
            key = M.Read32(phk);
            E.ProcessHeap.Free(phk);
            if (r != 0)
            {
                return r;
            }
        }

        string text = Utf16OrAnsi(data, wide);
        uint bytes = (uint)(text.Length + 1) * CharSize(wide);
        uint tmp = E.ProcessHeap.Alloc(bytes);
        WriteString(tmp, text, wide);
        uint result = Set(key, string.Empty, 1, tmp, bytes, wide);
        E.ProcessHeap.Free(tmp);
        if (key != hKey)
        {
            E.Handles.Close(key);
        }

        return result;
    }

    /// <summary>RegSetValueExA, RegSetValueExW: sets a value of a key.</summary>
    [ExportAnsiAndWide]
    public static uint RegSetValueEx(uint h, uint name, uint res, uint type, uint data, uint size, bool wide) => Set(h, Utf16OrAnsi(name, wide), type, data, size, wide);

    /// <summary>An open registry key handle.</summary>
    public sealed class RegKey
    {
        public required string Path;
    }
}
