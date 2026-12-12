using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcscmp
{
    public static int Call(uint a, uint b) => Math.Sign(string.CompareOrdinal(U(a), U(b)));
}
