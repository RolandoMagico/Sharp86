using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Shlwapi.ShlwapiShared;

namespace Sharp86.Shlwapi;

/// <summary>Removes everything from a path except its root ("C:\\", "\\\\server\\share").</summary>
[Dll("shlwapi.dll")]
public static class PathStripToRootA
{
    public static bool Call(uint path)
    {
        string p = A(path);
        string root;
        if (p.StartsWith(@"\\"))
        {
            int a = p.IndexOf('\\', 2);
            int b = a < 0 ? -1 : p.IndexOf('\\', a + 1);
            root = b < 0 ? p : p[..b];
        }
        else if (p.Length >= 2 && p[1] == ':') root = p.Length >= 3 && p[2] == '\\' ? p[..3] : p[..2];
        else if (p.StartsWith('\\')) root = "\\";
        else { E.WriteAnsiString(path, ""); return false; }
        E.WriteAnsiString(path, root);
        return true;
    }
}
