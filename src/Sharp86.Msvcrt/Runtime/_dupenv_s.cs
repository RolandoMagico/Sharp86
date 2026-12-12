using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _dupenv_s
{
    public static int Call(uint pBuf, uint pLen, uint name)
    {
        if (!E.Environment.TryGetValue(A(name), out var v))
        {
            M.Write32(pBuf, 0);
            if (pLen != 0)
                M.Write32(pLen, 0);
            return 0;
        }

        M.Write32(pBuf, Kernel32.Kernel32Shared.AllocAnsiCp(v));
        if (pLen != 0)
            M.Write32(pLen, (uint)v.Length + 1);
        return 0;
    }
}
