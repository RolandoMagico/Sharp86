using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wtoi
{
    public static int Call(uint s) => (int)ParseInteger(U(s), 10, out _, false, out _);
}
