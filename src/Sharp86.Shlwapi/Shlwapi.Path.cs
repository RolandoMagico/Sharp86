using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>shlwapi.dll: path functions.</content>
public static partial class Shlwapi
{
    public static string Combine(string a, string b) => b.Length > 1 && (b[1] == ':' || b.StartsWith("\\\\")) ? b : a.Length == 0 ? b : b.Length == 0 ? a : a.TrimEnd('\\') + "\\" + b.TrimStart('\\');

    public static string Normalize(string p)
    {
        var parts = new List<string>();
        foreach (var seg in p.Split('\\'))
        {
            if (seg == ".")
            {
                continue;
            }

            if (seg == ".." && parts.Count > 1)
            {
                parts.RemoveAt(parts.Count - 1);
                continue;
            }

            parts.Add(seg);
        }

        return string.Join('\\', parts);
    }

    public static string RemoveFileSpec(string p)
    {
        int i = p.LastIndexOf('\\');
        if (i < 0)
        {
            return string.Empty;
        }

        if (i == 2 && p[1] == ':')
        {
            return p[..3];
        }

        return p[..i];
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>PathAddBackslashA, PathAddBackslashW: adds a backslash to a path.</summary>
    [ExportAnsiAndWide]
    public static uint PathAddBackslash(uint p, bool wide)
    {
        string s = Utf16OrAnsi(p, wide);
        if (!s.EndsWith('\\'))
        {
            s += "\\";
        }

        WriteString(p, s, wide);
        return p + ((uint)s.Length * CharSize(wide));
    }

    /// <summary>PathAppendA, PathAppendW: appends a path to another one.</summary>
    [ExportAnsiAndWide]
    public static bool PathAppend(uint p, uint more, bool wide)
    {
        WriteString(p, Normalize(Combine(Utf16OrAnsi(p, wide), Utf16OrAnsi(more, wide))), wide);
        return true;
    }

    /// <summary>PathCanonicalizeA, PathCanonicalizeW: resolves "." and ".." in a path.</summary>
    [ExportAnsiAndWide]
    public static bool PathCanonicalize(uint dst, uint src, bool wide)
    {
        WriteString(dst, Normalize(Utf16OrAnsi(src, wide)), wide);
        return true;
    }

    /// <summary>PathCombineA, PathCombineW: joins two paths.</summary>
    [ExportAnsiAndWide]
    public static uint PathCombine(uint dst, uint a, uint b, bool wide)
    {
        WriteString(dst, Normalize(Combine(Utf16OrAnsi(a, wide), Utf16OrAnsi(b, wide))), wide);
        return dst;
    }

    /// <summary>PathFileExistsA, PathFileExistsW: checks whether a file exists.</summary>
    [ExportAnsiAndWide]
    public static bool PathFileExists(uint p, bool wide)
    {
        string h = E.Paths.ToHost(Utf16OrAnsi(p, wide));
        return File.Exists(h) || Directory.Exists(h);
    }

    /// <summary>PathFindExtensionA, PathFindExtensionW: returns a pointer to the extension of a path.</summary>
    [ExportAnsiAndWide]
    public static uint PathFindExtension(uint p, bool wide)
    {
        string s = Utf16OrAnsi(p, wide);
        int d = s.LastIndexOf('.');
        return p + ((uint)(d > s.LastIndexOf('\\') ? d : s.Length) * CharSize(wide));
    }

    /// <summary>PathFindFileNameA, PathFindFileNameW: returns a pointer to the file name of a path.</summary>
    [ExportAnsiAndWide]
    public static uint PathFindFileName(uint p, bool wide)
    {
        string s = Utf16OrAnsi(p, wide);
        return p + ((uint)(s.LastIndexOfAny(['\\', '/']) + 1) * CharSize(wide));
    }

    /// <summary>PathIsDirectoryA, PathIsDirectoryW: checks whether a path is a directory.</summary>
    [ExportAnsiAndWide]
    public static bool PathIsDirectory(uint p, bool wide) => Directory.Exists(E.Paths.ToHost(Utf16OrAnsi(p, wide)));

    /// <summary>PathIsRelativeA, PathIsRelativeW: checks whether a path is relative.</summary>
    [ExportAnsiAndWide]
    public static bool PathIsRelative(uint p, bool wide)
    {
        string s = Utf16OrAnsi(p, wide);
        return !(s.Length > 1 && s[1] == ':') && !s.StartsWith('\\');
    }

    /// <summary>PathIsUNCA, PathIsUNCW: checks whether a path is a UNC path ("\\\\server\\share").</summary>
    [ExportAnsiAndWide]
    public static bool PathIsUNC(uint path, bool wide) => Utf16OrAnsi(path, wide).StartsWith(@"\\\\") && !Utf16OrAnsi(path, wide).StartsWith(@"\\\\?\\");

    /// <summary>PathMatchSpecA, PathMatchSpecW: checks a file name against wildcard patterns separated by semicolons ("*.bmp;*.png").</summary>
    [ExportAnsiAndWide]
    public static bool PathMatchSpec(uint file, uint spec, bool wide)
    {
        string name = Utf16OrAnsi(file, wide);
        foreach (var s in Utf16OrAnsi(spec, wide).Split(';'))
        {
            string pattern = s.Trim();
            if (pattern.Length == 0)
            {
                continue;
            }

            if (pattern == "*.*" || pattern == "*")
            {
                return true;
            }

            var re = "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            if (System.Text.RegularExpressions.Regex.IsMatch(name, re, System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    [Export]
    public static void PathQuoteSpacesW(uint p)
    {
        string s = U(p);
        if (s.Contains(' '))
        {
            M.WriteUtf16(p, "\"" + s + "\"");
        }
    }

    /// <summary>PathRemoveExtensionA, PathRemoveExtensionW: removes the extension of a path.</summary>
    [ExportAnsiAndWide]
    public static void PathRemoveExtension(uint p, bool wide)
    {
        string s = Utf16OrAnsi(p, wide);
        int d = s.LastIndexOf('.');
        if (d > s.LastIndexOf('\\'))
        {
            WriteString(p, s[..d], wide);
        }
    }

    /// <summary>PathRemoveFileSpecA, PathRemoveFileSpecW: removes the last part of a path.</summary>
    [ExportAnsiAndWide]
    public static bool PathRemoveFileSpec(uint p, bool wide)
    {
        string s = Utf16OrAnsi(p, wide);
        WriteString(p, RemoveFileSpec(s), wide);
        return s.Contains('\\');
    }

    /// <summary>PathRenameExtensionA, PathRenameExtensionW: replaces the extension of a path.</summary>
    [ExportAnsiAndWide]
    public static bool PathRenameExtension(uint p, uint ext, bool wide)
    {
        PathRemoveExtension(p, wide);
        WriteString(p, Utf16OrAnsi(p, wide) + Utf16OrAnsi(ext, wide), wide);
        return true;
    }

    /// <summary>PathStripPathA, PathStripPathW: removes the directories of a path.</summary>
    [ExportAnsiAndWide]
    public static void PathStripPath(uint p, bool wide) => WriteString(p, Path.GetFileName(Utf16OrAnsi(p, wide).Replace('\\', '/')), wide);

    /// <summary>PathStripToRootA, PathStripToRootW: removes everything from a path except its root ("C:\\", "\\\\server\\share").</summary>
    [ExportAnsiAndWide]
    public static bool PathStripToRoot(uint path, bool wide)
    {
        string p = Utf16OrAnsi(path, wide);
        string root;
        if (p.StartsWith(@"\\"))
        {
            int a = p.IndexOf('\\', 2);
            int b = a < 0 ? -1 : p.IndexOf('\\', a + 1);
            root = b < 0 ? p : p[..b];
        }
        else if (p.Length >= 2 && p[1] == ':')
        {
            root = p.Length >= 3 && p[2] == '\\' ? p[..3] : p[..2];
        }
        else if (p.StartsWith('\\'))
        {
            root = "\\";
        }
        else
        {
            WriteString(path, string.Empty, wide);
            return false;
        }

        WriteString(path, root, wide);
        return true;
    }

    [Export]
    public static void PathUnquoteSpacesW(uint p)
    {
        string s = U(p);
        if (s.Length > 1 && s[0] == '"' && s[^1] == '"')
        {
            M.WriteUtf16(p, s[1..^1]);
        }
    }
}
