using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wsopen
{
    public static int Call(uint name, int flags, int share, int pmode) => OpenLow(U(name), flags);
}
