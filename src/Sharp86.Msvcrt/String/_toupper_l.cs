using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_toupper_l")]
public static class _toupper_l
{
    public static int Call(int c, uint l) => ToUpperC(c);
}
