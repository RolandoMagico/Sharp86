using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CompareStringEx
{
    public static int Call(uint name, uint flags, uint a, int na, uint b, int nb, uint ver, uint res, uint param) => Cmp3(ReadW(a, na), ReadW(b, nb), flags);
}
