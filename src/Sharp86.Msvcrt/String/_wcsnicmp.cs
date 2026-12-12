using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_wcsnicmp"), Export("_wcsnicmp_l")]
public static class _wcsnicmp
{
    public static int Call(uint a, uint b, uint n) => Math.Sign(string.Compare(M.ReadUtf16(a, (int)n), M.ReadUtf16(b, (int)n), StringComparison.OrdinalIgnoreCase));
}
