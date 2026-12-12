using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class iswdigit
{
    public static int Call(uint c) => c >= '0' && c <= '9' ? 4 : 0;
}
