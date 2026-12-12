using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wfopen_s
{
    public static int Call(uint pf, uint name, uint mode)
    {
        uint f = _wfopen.Call(name, mode);
        M.Write32(pf, f);
        return f == 0 ? GetErrno() : 0;
    }
}
