using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Shlwapi;

/// <summary>Shared state and helpers of the Shlwapi implementation (no exports).</summary>
public static partial class ShlwapiShared
{
    public static string Combine(string a, string b) => b.Length > 1 && (b[1] == ':' || b.StartsWith("\\\\")) ? b : a.Length == 0 ? b : b.Length == 0 ? a : a.TrimEnd('\\') + "\\" + b.TrimStart('\\');
    public static string Normalize(string p)
    {
        var parts = new List<string>();
        foreach (var seg in p.Split('\\'))
        {
            if (seg == ".")
                continue;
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
            return "";
        if (i == 2 && p[1] == ':')
            return p[..3];
        return p[..i];
    }
}
