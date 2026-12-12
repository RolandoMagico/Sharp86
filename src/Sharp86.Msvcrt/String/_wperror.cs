using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wperror
{
    public static void Call(uint msg) => E.Console.WriteText(true, (msg != 0 ? U(msg) + ": " : "") + ErrStr(GetErrno()) + "\n");
}
