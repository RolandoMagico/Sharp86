using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("__isascii"), Export("isascii")]
public static class __isascii
{
    public static int Call(int c) => (uint)c < 128 ? 1 : 0;
}
