using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("__iscsymf")]
public static class __iscsymf
{
    public static int Call(int c) => isalpha.Call(c) != 0 || c == '_' ? 1 : 0;
}
