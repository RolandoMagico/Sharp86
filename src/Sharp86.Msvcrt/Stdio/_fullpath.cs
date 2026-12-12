using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _fullpath
{
    public static uint Call(uint buf, uint path, uint size)
    {
        string full = Kernel32.Kernel32Shared.FullWinPath(A(path));
        if (buf == 0)
            return Kernel32.Kernel32Shared.AllocAnsiCp(full);
        E.WriteAnsiString(buf, full);
        return buf;
    }
}
