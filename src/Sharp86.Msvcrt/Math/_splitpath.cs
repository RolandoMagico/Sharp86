using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _splitpath
{
    public static void Call(uint path, uint drive, uint dir, uint fname, uint ext)
    {
        string p = A(path);
        string d = p.Length >= 2 && p[1] == ':' ? p[..2] : "";
        string rest = p[d.Length..];
        int slash = rest.LastIndexOfAny(['\\', '/']);
        string di = slash >= 0 ? rest[..(slash + 1)] : "";
        string file = rest[(slash + 1)..];
        int dot = file.LastIndexOf('.');
        string fn = dot >= 0 ? file[..dot] : file, ex = dot >= 0 ? file[dot..] : "";
        if (drive != 0)
            E.WriteAnsiString(drive, d);
        if (dir != 0)
            E.WriteAnsiString(dir, di);
        if (fname != 0)
            E.WriteAnsiString(fname, fn);
        if (ext != 0)
            E.WriteAnsiString(ext, ex);
    }
}
