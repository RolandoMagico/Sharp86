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

    public static List<(string section, List<(string key, string value)> entries)> ReadIni(string path)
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
            return string.Join("\0", ini.Select(s => s.section)) + (ini.Count > 0 ? "\0" : string.Empty);
        }

        var sec = ini.FirstOrDefault(s => string.Equals(s.section, app, StringComparison.OrdinalIgnoreCase));
        if (sec.entries == null)
        {
            return def;
        }

        if (key == null)
        {
            return string.Join("\0", sec.entries.Select(e => e.key)) + (sec.entries.Count > 0 ? "\0" : string.Empty);
        }

        var hit = sec.entries.FirstOrDefault(e => string.Equals(e.key, key, StringComparison.OrdinalIgnoreCase));
        return hit.key != null ? hit.value : def;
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
        var idx = ini.FindIndex(s => string.Equals(s.section, app, StringComparison.OrdinalIgnoreCase));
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

            var entries = ini[idx].entries;
            int k = entries.FindIndex(e => string.Equals(e.key, key, StringComparison.OrdinalIgnoreCase));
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

    [Export]
    public static uint GetPrivateProfileIntA(uint app, uint key, int def, uint file) => int.TryParse(IniGet(A(app), A(key), def.ToString(), A(file)), out int v) ? (uint)v : (uint)def;

    [Export]
    public static uint GetPrivateProfileIntW(uint app, uint key, int def, uint file) => int.TryParse(IniGet(U(app), U(key), def.ToString(), U(file)), out int v) ? (uint)v : (uint)def;

    [Export]
    public static uint GetPrivateProfileStringA(uint app, uint key, uint def, uint buf, uint size, uint file)
    {
        string v = IniGet(app == 0 ? null : A(app), key == 0 ? null : A(key), def == 0 ? string.Empty : A(def), A(file));
        return IniOut(v, buf, size, false, app == 0 || key == 0);
    }

    [Export]
    public static uint GetPrivateProfileStringW(uint app, uint key, uint def, uint buf, uint size, uint file)
    {
        string v = IniGet(app == 0 ? null : U(app), key == 0 ? null : U(key), def == 0 ? string.Empty : U(def), U(file));
        return IniOut(v, buf, size, true, app == 0 || key == 0);
    }

    /// <summary>Reads a number from win.ini.</summary>
    [Export]
    public static uint GetProfileIntA(uint app, uint key, int def) => GetPrivateProfileIntA(app, key, def, 0);

    /// <summary>Reads a number from win.ini.</summary>
    [Export]
    public static uint GetProfileIntW(uint app, uint key, int def) => int.TryParse(IniGet(U(app), U(key), def.ToString(), string.Empty), out int v) ? (uint)v : (uint)def;

    [Export]
    public static uint GetProfileStringA(uint app, uint key, uint def, uint buf, uint size) => GetPrivateProfileStringA(app, key, def, buf, size, 0);

    /// <summary>Replaces all keys of a section of an INI file ("key=value" strings, double-null terminated).</summary>
    [Export]
    public static bool WritePrivateProfileSectionA(uint app, uint data, uint file)
    {
        string section = A(app);
        var entries = new List<string>();
        for (uint p = data; ;)
        {
            string line = A(p);
            if (line.Length == 0)
            {
                break;
            }

            entries.Add(line);
            p += (uint)(line.Length + 1) * 1u;
        }

        string ini = file == 0 ? string.Empty : A(file);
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

    /// <summary>Replaces all keys of a section of an INI file ("key=value" strings, double-null terminated).</summary>
    [Export]
    public static bool WritePrivateProfileSectionW(uint app, uint data, uint file)
    {
        string section = U(app);
        var entries = new List<string>();
        for (uint p = data; ;)
        {
            string line = U(p);
            if (line.Length == 0)
            {
                break;
            }

            entries.Add(line);
            p += (uint)(line.Length + 1) * 2u;
        }

        string ini = file == 0 ? string.Empty : U(file);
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

    [Export]
    public static bool WritePrivateProfileStringA(uint app, uint key, uint value, uint file) => IniWrite(A(app), key == 0 ? null : A(key), value == 0 ? null : A(value), A(file));

    [Export]
    public static bool WritePrivateProfileStringW(uint app, uint key, uint value, uint file) => IniWrite(U(app), key == 0 ? null : U(key), value == 0 ? null : U(value), U(file));

    /// <summary>Replaces all keys of a section of win.ini.</summary>
    [Export]
    public static bool WriteProfileSectionA(uint app, uint data) => WritePrivateProfileSectionA(app, data, 0);

    /// <summary>Replaces all keys of a section of win.ini.</summary>
    [Export]
    public static bool WriteProfileSectionW(uint app, uint data) => WritePrivateProfileSectionW(app, data, 0);

    /// <summary>Writes a value to win.ini.</summary>
    [Export]
    public static bool WriteProfileStringA(uint app, uint key, uint value) => WritePrivateProfileStringA(app, key, value, 0);

    /// <summary>Writes a value to win.ini.</summary>
    [Export]
    public static bool WriteProfileStringW(uint app, uint key, uint value) => IniWrite(U(app), key == 0 ? null : U(key), value == 0 ? null : U(value), string.Empty);
}
