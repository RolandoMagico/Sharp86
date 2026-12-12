using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_wcsicmp"), Export("_wcsicmp_l"), Export("wcsicmp")]
public static class _wcsicmp
{
    public static int Call(uint a, uint b) => Math.Sign(string.Compare(U(a), U(b), StringComparison.OrdinalIgnoreCase));
}
