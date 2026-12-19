using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>advapi32.dll: registry storage: keys, values and import/export of .reg files.</content>
public static partial class Advapi32
{
    private static readonly (string LongName, string ShortName)[] Roots =
    [
        ("HKEY_CLASSES_ROOT", "HKCR"), ("HKEY_CURRENT_USER", "HKCU"), ("HKEY_LOCAL_MACHINE", "HKLM"),
        ("HKEY_USERS", "HKU"), ("HKEY_CURRENT_CONFIG", "HKCC"),
    ];

    /// <summary>
    /// Gets the registry: key path ("HKCU\\Software\\…") → values. It is loaded from and saved to a .reg file on drive C:
    /// (C:\\windows\\sharp86-registry.reg), so settings survive between runs like on Windows.
    /// </summary>
    public static Dictionary<string, Dictionary<string, (uint Type, byte[] Data)>> Store
    {
        get
        {
            if (E.State.TryGetValue("advapi32.registry", out var s))
            {
                return (Dictionary<string, Dictionary<string, (uint, byte[])>>)s;
            }

            var store = new Dictionary<string, Dictionary<string, (uint Type, byte[] Data)>>(StringComparer.OrdinalIgnoreCase);
            E.State["advapi32.registry"] = store;
            string file = RegistryFile;
            if (File.Exists(file))
            {
                try
                {
                    Import(File.ReadAllBytes(file), store);
                }
                catch (Exception ex)
                {
                    E.Log($"sharp86: registry file {file} could not be read: {ex.Message}");
                }
            }

            string loaded = Export(store);
            E.Exiting += () =>
            {
                string now = Export(store);
                if (now == loaded)
                {
                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, now, System.Text.Encoding.Unicode);
            };
            return store;
        }
    }

    public static string RegistryFile => E.Paths.ToHost(@"C:\windows\sharp86-registry.reg");

    /// <summary>
    /// Imports a .reg file ("REGEDIT4" in ANSI or "Windows Registry Editor Version 5.00" in UTF-16) into a store:
    /// [key], [-key], "name"=…, @=…, with string, dword:, hex:, hex(n): and - (delete) values.
    /// </summary>
    public static int Import(byte[] bytes, Dictionary<string, Dictionary<string, (uint Type, byte[] Data)>> store)
    {
        string text = bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE
            ? System.Text.Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2)
            : bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF
                ? System.Text.Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3)
                : Emulator.Ansi.GetString(bytes);
        var lines = new List<string>();
        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            string l = raw.TrimEnd();
            if (lines.Count > 0 && lines[^1].EndsWith('\\') && !lines[^1].TrimEnd().EndsWith("\"\\"))
            {
                lines[^1] = lines[^1][..^1] + l.TrimStart();
            }
            else
            {
                lines.Add(l);
            }
        }

        Dictionary<string, (uint Type, byte[] Data)>? current = null;
        int values = 0;
        foreach (var line in lines)
        {
            if (line.Length == 0 || line.StartsWith(';') || line.StartsWith("REGEDIT", StringComparison.OrdinalIgnoreCase) || line.StartsWith("Windows Registry Editor", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (line.StartsWith('['))
            {
                bool delete = line.StartsWith("[-");
                string path = line.Trim('[', ']', '-');
                string? key = ShortPath(path);
                current = null;
                if (key == null)
                {
                    continue;
                }

                if (delete)
                {
                    foreach (var k in store.Keys.Where(k => k.Equals(key, StringComparison.OrdinalIgnoreCase) || k.StartsWith(key + "\\", StringComparison.OrdinalIgnoreCase)).ToList())
                    {
                        store.Remove(k);
                    }

                    continue;
                }

                if (!store.TryGetValue(key, out current))
                {
                    store[key] = current = new(StringComparer.OrdinalIgnoreCase);
                }

                continue;
            }

            if (current == null)
            {
                continue;
            }

            string name;
            int eq;
            if (line.StartsWith('@'))
            {
                name = string.Empty;
                eq = line.IndexOf('=');
            }
            else if (line.StartsWith('"'))
            {
                int end = 1;
                var sb = new System.Text.StringBuilder();
                while (end < line.Length && line[end] != '"')
                {
                    if (line[end] == '\\' && end + 1 < line.Length)
                    {
                        end++;
                    }

                    sb.Append(line[end]);
                    end++;
                }

                name = sb.ToString();
                eq = line.IndexOf('=', end);
            }
            else
            {
                continue;
            }

            if (eq < 0)
            {
                continue;
            }

            string v = line[(eq + 1)..].Trim();
            if (v == "-")
            {
                current.Remove(name);
                continue;
            }

            if (v.StartsWith('"'))
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 1; i < v.Length && v[i] != '"'; i++)
                {
                    if (v[i] == '\\' && i + 1 < v.Length)
                    {
                        i++;
                    }

                    sb.Append(v[i]);
                }

                current[name] = (1, System.Text.Encoding.Unicode.GetBytes(sb + "\0"));
            }
            else if (v.StartsWith("dword:", StringComparison.OrdinalIgnoreCase))
            {
                current[name] = (4, BitConverter.GetBytes(Convert.ToUInt32(v[6..].Trim(), 16)));
            }
            else if (v.StartsWith("hex", StringComparison.OrdinalIgnoreCase))
            {
                uint type = 3;
                int colon = v.IndexOf(':');
                if (v[3] == '(')
                {
                    type = Convert.ToUInt32(v[4..v.IndexOf(')')], 16);
                }

                var data = v[(colon + 1)..].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(h => Convert.ToByte(h, 16)).ToArray();
                current[name] = (type, data);
            }
            else
            {
                continue;
            }

            values++;
        }

        return values;
    }

    /// <summary>Writes a store as a "Windows Registry Editor Version 5.00" .reg file.</summary>
    public static string Export(Dictionary<string, Dictionary<string, (uint Type, byte[] Data)>> store)
    {
        var sb = new System.Text.StringBuilder("Windows Registry Editor Version 5.00\r\n");
        foreach (var key in store.Keys.Order(StringComparer.OrdinalIgnoreCase))
        {
            string root = key.Split('\\')[0];
            string longRoot = Roots.FirstOrDefault(r => r.ShortName.Equals(root, StringComparison.OrdinalIgnoreCase)).LongName ?? root;
            sb.Append($"\r\n[{longRoot}{key[root.Length..]}]\r\n");
            foreach (var (name, (type, data)) in store[key].OrderBy(v => v.Key, StringComparer.OrdinalIgnoreCase))
            {
                string n = name.Length == 0 ? "@" : "\"" + name.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
                string value;
                if (type == 1 && data.Length % 2 == 0)
                {
                    value = "\"" + System.Text.Encoding.Unicode.GetString(data).TrimEnd('\0').Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
                }
                else if (type == 4 && data.Length == 4)
                {
                    value = "dword:" + BitConverter.ToUInt32(data).ToString("x8");
                }
                else
                {
                    value = (type == 3 ? "hex:" : $"hex({type:x}):") + string.Join(",", data.Select(b => b.ToString("x2")));
                }

                sb.Append($"{n}={value}\r\n");
            }
        }

        return sb.ToString();
    }

    /// <summary>Imports a .reg file into the registry (used by the --reg option).</summary>
    public static int ImportFile(string hostPath) => Import(File.ReadAllBytes(hostPath), Store);

    public static string? KeyPath(uint hKey) => hKey switch
    {
        0x80000000 => "HKCR",
        0x80000001 => "HKCU",
        0x80000002 => "HKLM",
        0x80000003 => "HKU",
        0x80000005 => "HKCC",
        _ => E.Handles.Get<RegKey>(hKey)?.Path,
    };

    public static uint Open(uint hKey, string sub, uint phk, bool create)
    {
        string? root = KeyPath(hKey);
        if (root == null)
        {
            return ERROR_INVALID_HANDLE;
        }

        string path = sub.Length == 0 ? root : root + "\\" + sub.Trim('\\');
        if (!Exists(path))
        {
            if (!create)
            {
                return ERROR_FILE_NOT_FOUND;
            }

            Store[path] = new(StringComparer.OrdinalIgnoreCase);
        }

        M.Write32(phk, E.Handles.Add(new RegKey { Path = path }));
        return 0;
    }

    public static uint Query(uint h, string name, uint pType, uint data, uint pSize, bool wide)
    {
        string? path = KeyPath(h);
        if (path == null || !Store.TryGetValue(path, out var vals) || !vals.TryGetValue(name, out var v))
        {
            return ERROR_FILE_NOT_FOUND;
        }

        byte[] bytes = v.Data;
        if (!wide && v.Type is 1 or 2)
        {
            bytes = Emulator.Ansi.GetBytes(System.Text.Encoding.Unicode.GetString(bytes));
        }

        if (pType != 0)
        {
            M.Write32(pType, v.Type);
        }

        if (pSize == 0)
        {
            return 0;
        }

        uint size = M.Read32(pSize);
        M.Write32(pSize, (uint)bytes.Length);
        if (data == 0)
        {
            return 0;
        }

        if (size < bytes.Length)
        {
            return ERROR_MORE_DATA;
        }

        M.Write(data, bytes);
        return 0;
    }

    public static uint Set(uint h, string name, uint type, uint data, uint size, bool wide)
    {
        string? path = KeyPath(h);
        if (path == null)
        {
            return ERROR_INVALID_HANDLE;
        }

        if (!Store.TryGetValue(path, out var vals))
        {
            Store[path] = vals = new(StringComparer.OrdinalIgnoreCase);
        }

        byte[] bytes = M.ReadBytes(data, (int)size);
        if (!wide && type is 1 or 2)
        {
            bytes = System.Text.Encoding.Unicode.GetBytes(Emulator.Ansi.GetString(bytes));
        }

        vals[name] = (type, bytes);
        return 0;
    }

    /// <summary>A key exists if it was created or if any key below it exists (intermediate keys).</summary>
    public static bool Exists(string path) =>
        path is "HKCR" or "HKCU" or "HKLM" or "HKU" or "HKCC" || Store.ContainsKey(path) ||
        Store.Keys.Any(k => k.StartsWith(path + "\\", StringComparison.OrdinalIgnoreCase));

    /// <summary>Names of the direct subkeys of a key, sorted like the Windows registry.</summary>
    public static List<string> SubKeys(string path)
    {
        string prefix = path + "\\";
        return Store.Keys.Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Select(k => k[prefix.Length..].Split('\\')[0])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Common part of RegEnumKey/RegEnumKeyEx: the subkey name at an index.</summary>
    public static uint EnumKey(uint hKey, uint index, uint buf, uint size, bool wide, out int length)
    {
        length = 0;
        string? path = KeyPath(hKey);
        if (path == null)
        {
            return ERROR_INVALID_HANDLE;
        }

        var subs = SubKeys(path);
        if (index >= subs.Count)
        {
            return ERROR_NO_MORE_ITEMS;
        }

        string name = subs[(int)index];
        length = name.Length;
        if (buf == 0 || size <= (uint)name.Length)
        {
            return ERROR_MORE_DATA;
        }

        if (wide)
        {
            M.WriteUtf16(buf, name);
        }
        else
        {
            E.WriteAnsiString(buf, name);
        }

        return 0;
    }

    private static string? ShortPath(string regPath)
    {
        foreach (var (l, s) in Roots)
            if (regPath.Equals(l, StringComparison.OrdinalIgnoreCase) || regPath.StartsWith(l + "\\", StringComparison.OrdinalIgnoreCase))
            {
                return s + regPath[l.Length..];
            }

        return null;
    }
}
