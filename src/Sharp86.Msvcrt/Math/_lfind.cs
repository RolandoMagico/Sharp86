using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _lfind
{
    public static uint Call(uint key, uint @base, uint pn, uint size, uint cmp)
    {
        uint n = M.Read32(pn);
        for (uint i = 0; i < n; i++)
            if (E.CallGuest(cmp, key, @base + i * size) == 0)
                return @base + i * size;
        return 0;
    }
}
