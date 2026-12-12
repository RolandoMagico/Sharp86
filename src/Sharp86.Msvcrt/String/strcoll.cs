using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("strcoll"), Export("_strcoll_l")]
public static class strcoll
{
    public static int Call(uint a, uint b) => strcmp.Call(a, b);
}
