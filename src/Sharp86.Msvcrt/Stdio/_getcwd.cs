using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _getcwd
{
    public static uint Call(uint buf, int size)
    {
        string cwd = E.Paths.ToWin(Directory.GetCurrentDirectory());
        if (buf == 0)
            return Kernel32.Kernel32Shared.AllocAnsiCp(cwd);
        if (Emulator.Ansi.GetByteCount(cwd) + 1 > size)
        {
            SetErrno(34);
            return 0;
        }

        E.WriteAnsiString(buf, cwd);
        return buf;
    }
}
