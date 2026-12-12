using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

/// <summary>Checks a file name against wildcard patterns separated by semicolons ("*.bmp;*.png").</summary>
[Dll("shlwapi.dll")]
public static class PathMatchSpecA
{
    public static bool Call(uint file, uint spec)
    {
        string name = A(file);
        foreach (var s in A(spec).Split(';'))
        {
            string pattern = s.Trim();
            if (pattern.Length == 0) continue;
            if (pattern == "*.*" || pattern == "*") return true;
            var re = "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            if (System.Text.RegularExpressions.Regex.IsMatch(name, re, System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return true;
        }
        return false;
    }
}
