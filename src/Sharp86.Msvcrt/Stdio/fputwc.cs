using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fputwc
{
    public static uint Call(uint c, uint f) => WriteString(f, ((char)c).ToString(), true) >= 0 ? c & 0xFFFF : 0xFFFF;
}
