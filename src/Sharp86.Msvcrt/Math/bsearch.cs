using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class bsearch
{
    public static uint Call(uint key, uint @base, uint n, uint size, uint cmp)
    {
        int lo = 0, hi = (int)n - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            uint p = @base + (uint)mid * size;
            int c = (int)E.CallGuest(cmp, key, p);
            if (c == 0)
                return p;
            if (c < 0)
                hi = mid - 1;
            else
                lo = mid + 1;
        }

        return 0;
    }
}
