using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: INI files (private profiles).</content>
public static partial class Kernel32
{
    // ------------------------------------------------------------------ INI files (GetPrivateProfileString & co.)
    public static string IniPath(string? file)
    {
        if (string.IsNullOrEmpty(file))
        {
            file = "win.ini";
        }

        if (!file.Contains('\\') && !file.Contains('/'))
        {
            file = @"C:\windows\" + file;
        }

        return E.Paths.ToHost(file);
    }

    public static List<(string Section, List<(string Key, string Value)> Entries)> ReadIni(string path)
    {
        var result = new List<(string, List<(string, string)>)>();
        if (!File.Exists(path))
        {
            return result;
        }

        List<(string, string)>? cur = null;
        foreach (var raw in File.ReadAllLines(path, Emulator.Ansi))
        {
            string line = raw.Trim();
            if (line.StartsWith('[') && line.Contains(']'))
            {
                cur = [];
                result.Add((line[1..line.IndexOf(']')].Trim(), cur));
            }
            else if (cur != null && line.Contains('=') && !line.StartsWith(';'))
            {
                int eq = line.IndexOf('=');
                string v = line[(eq + 1)..].Trim();
                if (v.Length >= 2 && v[0] == '"' && v[^1] == '"')
                {
                    v = v[1..^1];
                }

                cur.Add((line[..eq].Trim(), v));
            }
        }

        return result;
    }

    public static string IniGet(string? app, string? key, string def, string? file)
    {
        var ini = ReadIni(IniPath(file));
        if (app == null)
        {
            return string.Join("\0", ini.Select(s => s.Section)) + (ini.Count > 0 ? "\0" : string.Empty);
        }

        var sec = ini.FirstOrDefault(s => string.Equals(s.Section, app, StringComparison.OrdinalIgnoreCase));
        if (sec.Entries == null)
        {
            return def;
        }

        if (key == null)
        {
            return string.Join("\0", sec.Entries.Select(e => e.Key)) + (sec.Entries.Count > 0 ? "\0" : string.Empty);
        }

        var hit = sec.Entries.FirstOrDefault(e => string.Equals(e.Key, key, StringComparison.OrdinalIgnoreCase));
        return hit.Key != null ? hit.Value : def;
    }

    public static uint IniOut(string value, uint buf, uint size, bool wide, bool multi)
    {
        if (size == 0)
        {
            return 0;
        }

        int n = Math.Min(value.Length, (int)size - (multi ? 2 : 1));
        string s = value[..Math.Max(n, 0)];
        if (wide)
        {
            M.WriteUtf16(buf, s);
        }
        else
        {
            E.WriteAnsiString(buf, s);
        }

        if (multi)
        {
            if (wide)
            {
                M.Write16(buf + ((uint)(s.Length + 1) * 2), 0);
            }
            else
            {
                M.Write8(buf + (uint)s.Length + 1, 0);
            }
        }

        return (uint)s.Length;
    }

    public static bool IniWrite(string app, string? key, string? value, string file)
    {
        string path = IniPath(file);
        var ini = ReadIni(path);
        var idx = ini.FindIndex(s => string.Equals(s.Section, app, StringComparison.OrdinalIgnoreCase));
        if (key == null)
        {
            if (idx >= 0)
            {
                ini.RemoveAt(idx);
            }
        }
        else
        {
            if (idx < 0)
            {
                ini.Add((app, []));
                idx = ini.Count - 1;
            }

            var entries = ini[idx].Entries;
            int k = entries.FindIndex(e => string.Equals(e.Key, key, StringComparison.OrdinalIgnoreCase));
            if (value == null)
            {
                if (k >= 0)
                {
                    entries.RemoveAt(k);
                }
            }
            else if (k >= 0)
            {
                entries[k] = (key, value);
            }
            else
            {
                entries.Add((key, value));
            }
        }

        var sb = new StringBuilder();
        foreach (var (s, e) in ini)
        {
            sb.Append('[').Append(s).Append("]\r\n");
            foreach (var (k, v) in e)
                sb.Append(k).Append('=').Append(v).Append("\r\n");
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, sb.ToString(), Emulator.Ansi);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>GetPrivateProfileIntA, GetPrivateProfileIntW: reads a number from an INI file.</summary>
    [ExportAnsiAndWide]
    public static uint GetPrivateProfileInt(uint app, uint key, int def, uint file, bool wide) => int.TryParse(IniGet(Utf16OrAnsi(app, wide), Utf16OrAnsi(key, wide), def.ToString(), Utf16OrAnsi(file, wide)), out int v) ? (uint)v : (uint)def;

    /// <summary>GetPrivateProfileStringA, GetPrivateProfileStringW: reads a string from an INI file.</summary>
    [ExportAnsiAndWide]
    public static uint GetPrivateProfileString(uint app, uint key, uint def, uint buf, uint size, uint file, bool wide)
    {
        string v = IniGet(app == 0 ? null : Utf16OrAnsi(app, wide), key == 0 ? null : Utf16OrAnsi(key, wide), def == 0 ? string.Empty : Utf16OrAnsi(def, wide), Utf16OrAnsi(file, wide));
        return IniOut(v, buf, size, wide, app == 0 || key == 0);
    }

    /// <summary>GetProfileIntA, GetProfileIntW: reads a number from win.ini.</summary>
    [ExportAnsiAndWide]
    public static uint GetProfileInt(uint app, uint key, int def, bool wide) => GetPrivateProfileInt(app, key, def, 0, wide);

    [Export]
    public static uint GetProfileStringA(uint app, uint key, uint def, uint buf, uint size) => GetPrivateProfileString(app, key, def, buf, size, 0, false);

    /// <summary>WritePrivateProfileSectionA, WritePrivateProfileSectionW: replaces all keys of a section of an INI file ("key=value" strings, double-null terminated).</summary>
    [ExportAnsiAndWide]
    public static bool WritePrivateProfileSection(uint app, uint data, uint file, bool wide)
    {
        string section = Utf16OrAnsi(app, wide);
        var entries = new List<string>();
        for (uint p = data; ;)
        {
            string line = Utf16OrAnsi(p, wide);
            if (line.Length == 0)
            {
                break;
            }

            entries.Add(line);
            p += (uint)(line.Length + 1) * CharSize(wide);
        }

        string ini = file == 0 ? string.Empty : Utf16OrAnsi(file, wide);
        IniWrite(section, null, null, ini);              // replace the whole section
        foreach (var e in entries)
        {
            int eq = e.IndexOf('=');
            if (eq > 0)
            {
                IniWrite(section, e[..eq], e[(eq + 1)..], ini);
            }
        }

        return true;
    }

    /// <summary>WritePrivateProfileStringA, WritePrivateProfileStringW: writes a string to an INI file.</summary>
    [ExportAnsiAndWide]
    public static bool WritePrivateProfileString(uint app, uint key, uint value, uint file, bool wide) => IniWrite(Utf16OrAnsi(app, wide), key == 0 ? null : Utf16OrAnsi(key, wide), value == 0 ? null : Utf16OrAnsi(value, wide), Utf16OrAnsi(file, wide));

    /// <summary>WriteProfileSectionA, WriteProfileSectionW: replaces all keys of a section of win.ini.</summary>
    [ExportAnsiAndWide]
    public static bool WriteProfileSection(uint app, uint data, bool wide) => WritePrivateProfileSection(app, data, 0, wide);

    /// <summary>WriteProfileStringA, WriteProfileStringW: writes a value to win.ini.</summary>
    [ExportAnsiAndWide]
    public static bool WriteProfileString(uint app, uint key, uint value, bool wide) => WritePrivateProfileString(app, key, value, 0, wide);
}
