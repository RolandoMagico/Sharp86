using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Replaces all keys of a section of an INI file ("key=value" strings, double-null terminated).</summary>
[Dll("kernel32.dll")]
public static class WritePrivateProfileSectionW
{
    public static bool Call(uint app, uint data, uint file)
    {
        string section = U(app);
        var entries = new List<string>();
        for (uint p = data; ; )
        {
            string line = U(p);
            if (line.Length == 0) break;
            entries.Add(line);
            p += (uint)(line.Length + 1) * 2u;
        }
        string ini = file == 0 ? "" : U(file);
        IniWrite(section, null, null, ini);              // replace the whole section
        foreach (var e in entries)
        {
            int eq = e.IndexOf('=');
            if (eq > 0) IniWrite(section, e[..eq], e[(eq + 1)..], ini);
        }
        return true;
    }
}
