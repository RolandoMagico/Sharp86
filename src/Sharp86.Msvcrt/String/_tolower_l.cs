using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_tolower_l")]
public static class _tolower_l
{
    public static int Call(int c, uint l) => ToLowerC(c);
}
