using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class getenv_s
{
    public static int Call(uint pLen, uint buf, uint size, uint name)
    {
        if (!E.Environment.TryGetValue(A(name), out var v))
        {
            if (pLen != 0)
                M.Write32(pLen, 0);
            if (buf != 0 && size > 0)
                M.Write8(buf, 0);
            return 0;
        }

        if (pLen != 0)
            M.Write32(pLen, (uint)v.Length + 1);
        if (buf == 0 || size == 0)
            return 0;
        if (size < v.Length + 1)
            return 34;
        E.WriteAnsiString(buf, v);
        return 0;
    }
}
