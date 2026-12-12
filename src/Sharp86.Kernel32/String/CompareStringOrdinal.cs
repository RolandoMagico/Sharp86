using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CompareStringOrdinal
{
    public static int Call(uint a, int na, uint b, int nb, bool ignoreCase) => Cmp3(ReadW(a, na), ReadW(b, nb), ignoreCase ? 1u : 0u);
}
