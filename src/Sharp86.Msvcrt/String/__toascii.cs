using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("__toascii"), Export("toascii")]
public static class __toascii
{
    public static int Call(int c) => c & 0x7F;
}
