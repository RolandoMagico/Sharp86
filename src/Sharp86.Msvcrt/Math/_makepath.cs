using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _makepath
{
    public static void Call(uint buf, uint drive, uint dir, uint fname, uint ext)
    {
        var sb = new StringBuilder();
        if (drive != 0 && M.Read8(drive) != 0)
        {
            sb.Append(A(drive));
            if (!sb.ToString().EndsWith(':'))
                sb.Append(':');
        }

        if (dir != 0 && M.Read8(dir) != 0)
        {
            sb.Append(A(dir));
            if (sb[^1] != '\\' && sb[^1] != '/')
                sb.Append('\\');
        }

        if (fname != 0)
            sb.Append(A(fname));
        if (ext != 0 && M.Read8(ext) != 0)
        {
            string e = A(ext);
            if (!e.StartsWith('.'))
                sb.Append('.');
            sb.Append(e);
        }

        E.WriteAnsiString(buf, sb.ToString());
    }
}
