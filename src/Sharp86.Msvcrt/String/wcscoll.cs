using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("wcscoll"), Export("_wcscoll_l")]
public static class wcscoll
{
    public static int Call(uint a, uint b) => wcscmp.Call(a, b);
}
