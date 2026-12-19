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

    [Export]
    public static uint PathAddBackslashA(uint p)
    {
        string s = A(p);
        if (!s.EndsWith('\\'))
        {
            s += "\\";
        }

        E.WriteAnsiString(p, s);
        return p + (uint)s.Length;
    }

    [Export]
    public static uint PathAddBackslashW(uint p)
    {
        string s = U(p);
        if (!s.EndsWith('\\'))
        {
            s += "\\";
        }

        M.WriteUtf16(p, s);
        return p + ((uint)s.Length * 2);
    }

    [Export]
    public static bool PathAppendA(uint p, uint more)
    {
        E.WriteAnsiString(p, Normalize(Combine(A(p), A(more))));
        return true;
    }

    [Export]
    public static bool PathAppendW(uint p, uint more)
    {
        M.WriteUtf16(p, Normalize(Combine(U(p), U(more))));
        return true;
    }

    [Export]
    public static bool PathCanonicalizeA(uint dst, uint src)
    {
        E.WriteAnsiString(dst, Normalize(A(src)));
        return true;
    }

    [Export]
    public static bool PathCanonicalizeW(uint dst, uint src)
    {
        M.WriteUtf16(dst, Normalize(U(src)));
        return true;
    }

    [Export]
    public static uint PathCombineA(uint dst, uint a, uint b)
    {
        E.WriteAnsiString(dst, Normalize(Combine(A(a), A(b))));
        return dst;
    }

    [Export]
    public static uint PathCombineW(uint dst, uint a, uint b)
    {
        M.WriteUtf16(dst, Normalize(Combine(U(a), U(b))));
        return dst;
    }

    [Export]
    public static bool PathFileExistsA(uint p)
    {
        string h = E.Paths.ToHost(A(p));
        return File.Exists(h) || Directory.Exists(h);
    }

    [Export]
    public static bool PathFileExistsW(uint p)
    {
        string h = E.Paths.ToHost(U(p));
        return File.Exists(h) || Directory.Exists(h);
    }

    [Export]
    public static uint PathFindExtensionA(uint p)
    {
        string s = A(p);
        int d = s.LastIndexOf('.');
        return p + (uint)(d > s.LastIndexOf('\\') ? d : s.Length);
    }

    [Export]
    public static uint PathFindExtensionW(uint p)
    {
        string s = U(p);
        int d = s.LastIndexOf('.');
        return p + ((uint)(d > s.LastIndexOf('\\') ? d : s.Length) * 2);
    }

    [Export]
    public static uint PathFindFileNameA(uint p)
    {
        string s = A(p);
        return p + (uint)(s.LastIndexOfAny(['\\', '/']) + 1);
    }

    [Export]
    public static uint PathFindFileNameW(uint p)
    {
        string s = U(p);
        return p + ((uint)(s.LastIndexOfAny(['\\', '/']) + 1) * 2);
    }

    [Export]
    public static bool PathIsDirectoryA(uint p) => Directory.Exists(E.Paths.ToHost(A(p)));

    [Export]
    public static bool PathIsDirectoryW(uint p) => Directory.Exists(E.Paths.ToHost(U(p)));

    [Export]
    public static bool PathIsRelativeA(uint p)
    {
        string s = A(p);
        return !(s.Length > 1 && s[1] == ':') && !s.StartsWith('\\');
    }

    [Export]
    public static bool PathIsRelativeW(uint p)
    {
        string s = U(p);
        return !(s.Length > 1 && s[1] == ':') && !s.StartsWith('\\');
    }

    /// <summary>Checks whether a path is a UNC path ("\\\\server\\share").</summary>
    [Export]
    public static bool PathIsUNCA(uint path) => A(path).StartsWith(@"\\\\") && !A(path).StartsWith(@"\\\\?\\");

    /// <summary>Checks whether a path is a UNC path ("\\\\server\\share").</summary>
    [Export]
    public static bool PathIsUNCW(uint path) => U(path).StartsWith(@"\\\\") && !U(path).StartsWith(@"\\\\?\\");

    /// <summary>Checks a file name against wildcard patterns separated by semicolons ("*.bmp;*.png").</summary>
    [Export]
    public static bool PathMatchSpecA(uint file, uint spec)
    {
        string name = A(file);
        foreach (var s in A(spec).Split(';'))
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

    /// <summary>Checks a file name against wildcard patterns separated by semicolons ("*.bmp;*.png").</summary>
    [Export]
    public static bool PathMatchSpecW(uint file, uint spec)
    {
        string name = U(file);
        foreach (var s in U(spec).Split(';'))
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

    [Export]
    public static void PathRemoveExtensionA(uint p)
    {
        string s = A(p);
        int d = s.LastIndexOf('.');
        if (d > s.LastIndexOf('\\'))
        {
            E.WriteAnsiString(p, s[..d]);
        }
    }

    [Export]
    public static void PathRemoveExtensionW(uint p)
    {
        string s = U(p);
        int d = s.LastIndexOf('.');
        if (d > s.LastIndexOf('\\'))
        {
            M.WriteUtf16(p, s[..d]);
        }
    }

    [Export]
    public static bool PathRemoveFileSpecA(uint p)
    {
        string s = A(p);
        E.WriteAnsiString(p, RemoveFileSpec(s));
        return s.Contains('\\');
    }

    [Export]
    public static bool PathRemoveFileSpecW(uint p)
    {
        string s = U(p);
        M.WriteUtf16(p, RemoveFileSpec(s));
        return s.Contains('\\');
    }

    [Export]
    public static bool PathRenameExtensionA(uint p, uint ext)
    {
        PathRemoveExtensionA(p);
        E.WriteAnsiString(p, A(p) + A(ext));
        return true;
    }

    [Export]
    public static bool PathRenameExtensionW(uint p, uint ext)
    {
        PathRemoveExtensionW(p);
        M.WriteUtf16(p, U(p) + U(ext));
        return true;
    }

    [Export]
    public static void PathStripPathA(uint p) => E.WriteAnsiString(p, Path.GetFileName(A(p).Replace('\\', '/')));

    [Export]
    public static void PathStripPathW(uint p) => M.WriteUtf16(p, Path.GetFileName(U(p).Replace('\\', '/')));

    /// <summary>Removes everything from a path except its root ("C:\\", "\\\\server\\share").</summary>
    [Export]
    public static bool PathStripToRootA(uint path)
    {
        string p = A(path);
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
            E.WriteAnsiString(path, string.Empty);
            return false;
        }

        E.WriteAnsiString(path, root);
        return true;
    }

    /// <summary>Removes everything from a path except its root ("C:\\", "\\\\server\\share").</summary>
    [Export]
    public static bool PathStripToRootW(uint path)
    {
        string p = U(path);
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
            M.WriteUtf16(path, string.Empty);
            return false;
        }

        M.WriteUtf16(path, root);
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
