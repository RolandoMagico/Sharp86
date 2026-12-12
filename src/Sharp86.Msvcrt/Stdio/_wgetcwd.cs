using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wgetcwd
{
    public static uint Call(uint buf, int size)
    {
        string cwd = E.Paths.ToWin(Directory.GetCurrentDirectory());
        if (buf == 0)
            return E.AllocUtf16(cwd);
        if (cwd.Length + 1 > size)
        {
            SetErrno(34);
            return 0;
        }

        M.WriteUtf16(buf, cwd);
        return buf;
    }
}
