using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class perror
{
    public static void Call(uint msg)
    {
        string m = msg != 0 && M.Read8(msg) != 0 ? A(msg) + ": " : "";
        E.Console.WriteText(true, m + ErrStr(GetErrno()) + "\n");
    }
}
