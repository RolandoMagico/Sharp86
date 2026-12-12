using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_findfirst64"), Export("_findfirsti64")]
public static class _findfirst64
{
    public static int Call(uint spec, uint data) => FindFirstCore(A(spec), data, 2);
}
