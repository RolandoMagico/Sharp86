using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Comdlg32;

/// <summary>Returns the file name (without directory) of a path.</summary>
[Dll("comdlg32.dll")]
public static class GetFileTitleW
{
    public static int Call(uint file, uint buf, uint size)
    {
        string name = U(file).Replace('/', '\\');
        name = name[(name.LastIndexOf('\\') + 1)..];
        name = name[(name.LastIndexOf(':') + 1)..];
        if (name.Length == 0 || name.IndexOfAny(['*', '?', '<', '>', '|']) >= 0) return -1;
        if (buf == 0 || size <= (uint)name.Length) return name.Length + 1;
        M.WriteUtf16(buf, name);
        return 0;
    }
}
